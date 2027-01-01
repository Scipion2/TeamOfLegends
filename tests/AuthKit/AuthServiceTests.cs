// Tests of the authentication service: registration, login, lockout, refresh rotation, reuse detection, logout, rehash.
using System;
using System.Threading;
using System.Threading.Tasks;
using AuthKit.Abstractions;
using AuthKit.Memory;
using AuthKit.Model;
using AuthKit.Passwords;
using AuthKit.Service;
using AuthKit.Sessions;
using AuthKit.Tests.Support;
using AuthKit.Throttle;
using AuthKit.Tokens;
using Xunit;

namespace AuthKit.Tests
{

    public sealed class AuthServiceTests
    {

        private const string GoodPassword="Correct-Horse-Battery-9"; // allow-secret: dummy password used by the tests only

        private sealed class Fixture
        {

            public ManualTimeProvider Clock { get; }=new ManualTimeProvider();
            public MemoryUserCredentialStore Users { get; }=new MemoryUserCredentialStore();
            public MemorySessionStore Sessions { get; }=new MemorySessionStore();
            public Pbkdf2PasswordHasher Hasher { get; }
            public AuthService Service { get; }

            public Fixture(int Iterations=1000)
            {

                Hasher=new Pbkdf2PasswordHasher(Iterations);

                JwtOptions Options=new JwtOptions
                {

                    Issuer="test-issuer",
                    Audience="test-audience",
                    SigningKey=new byte[32] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32 },

                };

                Service=new AuthService(Hasher, new JwtTokenService(Options, Clock), Users, Sessions, new MemoryLoginThrottle(Clock), Clock);

            }// Builds a service over in-memory stores and a simulated clock.

        }// Everything a test needs.

        private static CancellationToken Token
        {

            get
            {

                return TestContext.Current.CancellationToken;

            }

        }// Shortcut for the test cancellation token.

        [Fact]
        public async Task RegisterThenLoginIgnoresLoginCaseAndSpaces()
        {

            Fixture Fix=new Fixture();

            AuthResult Registered=await Fix.Service.RegisterAsync("Alice", GoodPassword, Token);
            AuthResult LoggedIn=await Fix.Service.LoginAsync("  ALICE ", GoodPassword, Token);

            Assert.True(Registered.IsSuccess);
            Assert.True(LoggedIn.IsSuccess);
            Assert.Equal(Registered.UserId, LoggedIn.UserId);

            TokenValidation Validation=await Fix.Service.GetAccessValidationAsync(LoggedIn.AccessToken!);

            Assert.True(Validation.IsValid);
            Assert.Equal(LoggedIn.UserId, Validation.UserId);

        }// "Alice" and " ALICE " are the same account.

        [Fact]
        public async Task RegisterRefusesWeakPasswordsDuplicatesAndBadLogins()
        {

            Fixture Fix=new Fixture();

            Assert.Equal(AuthError.WeakPassword, (await Fix.Service.RegisterAsync("alice", "short", Token)).Error);
            Assert.Equal(AuthError.InvalidLogin, (await Fix.Service.RegisterAsync("   ", GoodPassword, Token)).Error);
            Assert.Equal(AuthError.InvalidLogin, (await Fix.Service.RegisterAsync(new string('a', 65), GoodPassword, Token)).Error);

            Assert.True((await Fix.Service.RegisterAsync("alice", GoodPassword, Token)).IsSuccess);

            Assert.Equal(AuthError.LoginAlreadyUsed, (await Fix.Service.RegisterAsync("ALICE", GoodPassword, Token)).Error);

        }// Each refusal has its own error.

        [Fact]
        public async Task UnknownLoginAndWrongPasswordGiveTheSameError()
        {

            Fixture Fix=new Fixture();

            await Fix.Service.RegisterAsync("alice", GoodPassword, Token);

            AuthResult Unknown=await Fix.Service.LoginAsync("nobody", GoodPassword, Token);
            AuthResult Wrong=await Fix.Service.LoginAsync("alice", "Wrong-Password-1", Token);

            Assert.Equal(AuthError.InvalidCredentials, Unknown.Error);
            Assert.Equal(AuthError.InvalidCredentials, Wrong.Error);

        }// Nothing reveals whether the login exists.

        [Fact]
        public async Task FiveFailuresLockTheAccountEvenForTheRightPasswordUntilTheDelayPasses()
        {

            Fixture Fix=new Fixture();

            await Fix.Service.RegisterAsync("alice", GoodPassword, Token);

            for(int Index=0; Index<5; Index++)
                await Fix.Service.LoginAsync("alice", "Wrong-Password-1", Token);

            Assert.Equal(AuthError.AccountLocked, (await Fix.Service.LoginAsync("alice", GoodPassword, Token)).Error);

            Fix.Clock.SetAdvance(TimeSpan.FromMinutes(15));

            Assert.True((await Fix.Service.LoginAsync("alice", GoodPassword, Token)).IsSuccess);

        }// The lock is strict, then it lifts.

        [Fact]
        public async Task UnknownLoginsAreThrottledToo()
        {

            Fixture Fix=new Fixture();

            for(int Index=0; Index<5; Index++)
                await Fix.Service.LoginAsync("ghost", GoodPassword, Token);

            Assert.Equal(AuthError.AccountLocked, (await Fix.Service.LoginAsync("ghost", GoodPassword, Token)).Error);

        }// Locking only existing accounts would reveal which ones exist.

        [Fact]
        public async Task OverlongPasswordIsRefusedWithoutHashing()
        {

            Fixture Fix=new Fixture();

            await Fix.Service.RegisterAsync("alice", GoodPassword, Token);

            Assert.Equal(AuthError.InvalidCredentials, (await Fix.Service.LoginAsync("alice", new string('a', 100000), Token)).Error);

        }// Protects the CPU.

        [Fact]
        public async Task RefreshRotatesTheTokenAndReuseOfTheOldOneClosesEverySession()
        {

            Fixture Fix=new Fixture();

            AuthResult First=await Fix.Service.RegisterAsync("alice", GoodPassword, Token);
            AuthResult Second=await Fix.Service.RefreshAsync(First.RefreshToken!, Token);

            Assert.True(Second.IsSuccess);
            Assert.NotEqual(First.RefreshToken, Second.RefreshToken);

            // The first token is used again: theft suspected.
            Assert.Equal(AuthError.InvalidRefreshToken, (await Fix.Service.RefreshAsync(First.RefreshToken!, Token)).Error);

            // The legitimate new token is now dead too.
            Assert.Equal(AuthError.InvalidRefreshToken, (await Fix.Service.RefreshAsync(Second.RefreshToken!, Token)).Error);

        }// Rotation, then reuse detection.

        [Fact]
        public async Task ExpiredAndUnknownRefreshTokensAreRefused()
        {

            Fixture Fix=new Fixture();

            AuthResult First=await Fix.Service.RegisterAsync("alice", GoodPassword, Token);

            Assert.Equal(AuthError.InvalidRefreshToken, (await Fix.Service.RefreshAsync("not-a-token", Token)).Error);

            Fix.Clock.SetAdvance(TimeSpan.FromDays(31));

            Assert.Equal(AuthError.InvalidRefreshToken, (await Fix.Service.RefreshAsync(First.RefreshToken!, Token)).Error);

        }// 30 days of validity.

        [Fact]
        public async Task LogoutRevokesTheSessionAndCanBeRepeated()
        {

            Fixture Fix=new Fixture();

            AuthResult First=await Fix.Service.RegisterAsync("alice", GoodPassword, Token);

            await Fix.Service.LogoutAsync(First.RefreshToken!, Token);
            await Fix.Service.LogoutAsync(First.RefreshToken!, Token);
            await Fix.Service.LogoutAsync("unknown", Token);

            Assert.Equal(AuthError.InvalidRefreshToken, (await Fix.Service.RefreshAsync(First.RefreshToken!, Token)).Error);

        }// Logging out twice is harmless.

        [Fact]
        public async Task LoginUpgradesAHashMadeWithALowerCost()
        {

            Fixture Fix=new Fixture(2000);
            string OldHash=new Pbkdf2PasswordHasher(1000).GetHash(GoodPassword);

            await Fix.Users.SetNewUserAsync(new UserCredential("user-1", "alice", OldHash), Token);

            Assert.True((await Fix.Service.LoginAsync("alice", GoodPassword, Token)).IsSuccess);

            UserCredential? Stored=await Fix.Users.GetByLoginAsync("alice", Token);

            Assert.StartsWith("pbkdf2-sha256$2000$", Stored!.PasswordHash, StringComparison.Ordinal);
            Assert.True((await Fix.Service.LoginAsync("alice", GoodPassword, Token)).IsSuccess);

        }// The new hash replaces the old one, and the password still works.

        [Fact]
        public async Task ResultAndRefreshHashNeverExposeTheToken()
        {

            Fixture Fix=new Fixture();

            AuthResult Result=await Fix.Service.RegisterAsync("alice", GoodPassword, Token);

            Assert.DoesNotContain(Result.RefreshToken!, Result.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain(Result.AccessToken!, Result.ToString(), StringComparison.Ordinal);

            Session? Stored=await ((ISessionStore)Fix.Sessions).GetByRefreshHashAsync(RefreshTokenGenerator.GetHash(Result.RefreshToken!), Token);

            Assert.NotNull(Stored);
            Assert.NotEqual(Result.RefreshToken, Stored.RefreshHash);

        }// Only the hash of the refresh token is stored.

    }

}
