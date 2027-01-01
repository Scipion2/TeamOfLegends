// Registration, login, refresh token rotation and logout. Unknown login and wrong password are indistinguishable (same error, comparable duration).
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AuthKit.Abstractions;
using AuthKit.Model;
using AuthKit.Passwords;
using AuthKit.Sessions;
using AuthKit.Tokens;

namespace AuthKit.Service
{

    public sealed class AuthService
    {

        private readonly IPasswordHasher Hasher;
        private readonly ITokenService Tokens;
        private readonly IUserCredentialStore Users;
        private readonly ISessionStore Sessions;
        private readonly ILoginThrottle Throttle;
        private readonly TimeProvider Time;
        private readonly AuthServiceOptions Options;

        // Hash of a random password nobody knows: checked when the login is unknown, so that the duration does not reveal it.
        private readonly string DummyHash;

        public AuthService(
            IPasswordHasher Hasher,
            ITokenService Tokens,
            IUserCredentialStore Users,
            ISessionStore Sessions,
            ILoginThrottle Throttle,
            TimeProvider? Time=null,
            AuthServiceOptions? Options=null)
        {

            this.Hasher=Hasher;
            this.Tokens=Tokens;
            this.Users=Users;
            this.Sessions=Sessions;
            this.Throttle=Throttle;
            this.Time=Time??TimeProvider.System;
            this.Options=Options??new AuthServiceOptions();
            this.DummyHash=Hasher.GetHash(Guid.NewGuid().ToString("N"));

        }// Stores the collaborators and prepares the dummy hash.

        public async Task<AuthResult> RegisterAsync(string Login, string Password, CancellationToken CancelToken)
        {

            string? NormalizedLogin=GetNormalizedLogin(Login);

            if(NormalizedLogin is null)
                return AuthResult.GetFailure(AuthError.InvalidLogin);

            if(!PasswordPolicy.IsAcceptable(Password))
                return AuthResult.GetFailure(AuthError.WeakPassword);

            UserCredential User=new UserCredential(Guid.NewGuid().ToString("N"), NormalizedLogin, Hasher.GetHash(Password));

            if(!await Users.SetNewUserAsync(User, CancelToken).ConfigureAwait(false))
                return AuthResult.GetFailure(AuthError.LoginAlreadyUsed);

            return await GetNewSessionResultAsync(User.UserId, CancelToken).ConfigureAwait(false);

        }// Creates the account, then signs the user in.

        public async Task<AuthResult> LoginAsync(string Login, string Password, CancellationToken CancelToken)
        {

            string? NormalizedLogin=GetNormalizedLogin(Login);

            if(NormalizedLogin is null)
                return AuthResult.GetFailure(AuthError.InvalidCredentials);

            // The key is the login only: an attacker can lock a known login for 15 minutes (accepted trade-off, the server can add its own per-address limit).
            if(Throttle.IsLocked(NormalizedLogin))
                return AuthResult.GetFailure(AuthError.AccountLocked);

            // A very long password is refused before any hashing, so that it cannot be used to burn CPU.
            if(Password.Length>PasswordPolicy.MaximumLength)
            {

                Throttle.SetFailure(NormalizedLogin);

                return AuthResult.GetFailure(AuthError.InvalidCredentials);

            }

            UserCredential? User=await Users.GetByLoginAsync(NormalizedLogin, CancelToken).ConfigureAwait(false);

            // The hash is always computed, known user or not.
            bool IsValid=Hasher.IsPasswordValid(Password, User?.PasswordHash??DummyHash);

            if(User is null || !IsValid)
            {

                Throttle.SetFailure(NormalizedLogin);

                return AuthResult.GetFailure(AuthError.InvalidCredentials);

            }

            Throttle.SetSuccess(NormalizedLogin);

            if(Hasher.IsRehashNeeded(User.PasswordHash))
                await Users.SetPasswordHashAsync(User.UserId, Hasher.GetHash(Password), CancelToken).ConfigureAwait(false);

            return await GetNewSessionResultAsync(User.UserId, CancelToken).ConfigureAwait(false);

        }// Checks the password, upgrades an old hash, and opens a session.

        public async Task<AuthResult> RefreshAsync(string RefreshToken, CancellationToken CancelToken)
        {

            Session? Current=await Sessions.GetByRefreshHashAsync(RefreshTokenGenerator.GetHash(RefreshToken), CancelToken).ConfigureAwait(false);

            if(Current is null)
                return AuthResult.GetFailure(AuthError.InvalidRefreshToken);

            // A revoked token presented again means it was copied: every session of the user is closed.
            // Two simultaneous refreshes with the same token therefore also end in a logout (strict on purpose).
            if(Current.IsRevoked)
            {

                await Sessions.SetAllRevokedAsync(Current.UserId, CancelToken).ConfigureAwait(false);

                return AuthResult.GetFailure(AuthError.InvalidRefreshToken);

            }

            if(Current.ExpiresAt<=Time.GetUtcNow())
            {

                await Sessions.SetRevokedAsync(Current.Id, CancelToken).ConfigureAwait(false);

                return AuthResult.GetFailure(AuthError.InvalidRefreshToken);

            }

            // Rotation: the old token dies, a new one is issued.
            await Sessions.SetRevokedAsync(Current.Id, CancelToken).ConfigureAwait(false);

            return await GetNewSessionResultAsync(Current.UserId, CancelToken).ConfigureAwait(false);

        }// Exchanges a valid refresh token for a new pair of tokens.

        public async Task LogoutAsync(string RefreshToken, CancellationToken CancelToken)
        {

            Session? Current=await Sessions.GetByRefreshHashAsync(RefreshTokenGenerator.GetHash(RefreshToken), CancelToken).ConfigureAwait(false);

            if(Current is not null)
                await Sessions.SetRevokedAsync(Current.Id, CancelToken).ConfigureAwait(false);

        }// Revokes the session of this token; unknown tokens are ignored (logging out twice is not an error).

        public Task<TokenValidation> GetAccessValidationAsync(string AccessToken)
        {

            return Tokens.GetValidationAsync(AccessToken);

        }// Validates an access token.

        private string? GetNormalizedLogin(string Login)
        {

            string Trimmed=Login.Trim();

            if(Trimmed.Length==0 || Trimmed.Length>Options.MaximumLoginLength)
                return null;

            return Trimmed.ToLowerInvariant();

        }// Trims and lowercases the login; null when it is empty or too long.

        private async Task<AuthResult> GetNewSessionResultAsync(string UserId, CancellationToken CancelToken)
        {

            string RefreshToken=RefreshTokenGenerator.GetNewToken();
            DateTimeOffset Now=Time.GetUtcNow();

            Session NewSession=new Session(Guid.NewGuid().ToString("N"), UserId, RefreshTokenGenerator.GetHash(RefreshToken), Now, Now+Options.RefreshLifetime, false);

            await Sessions.SetSessionAsync(NewSession, CancelToken).ConfigureAwait(false);

            return AuthResult.GetSuccess(UserId, Tokens.GetAccessToken(UserId), RefreshToken);

        }// Stores a new session and builds the pair of tokens.

    }

}
