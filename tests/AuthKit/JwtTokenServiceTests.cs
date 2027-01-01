// Tests of the JWT access tokens: validity, expiry, tampering, wrong algorithm, wrong issuer.
using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using AuthKit.Tests.Support;
using AuthKit.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace AuthKit.Tests
{

    public sealed class JwtTokenServiceTests
    {

        private static readonly byte[] Key=RandomNumberGenerator.GetBytes(64);

        private static JwtOptions GetOptions(byte[]? SigningKey=null)
        {

            return new JwtOptions
            {

                Issuer="test-issuer",
                Audience="test-audience",
                SigningKey=SigningKey??Key,

            };

        }// Options with the shared test key.

        private static string GetForeignToken(string Algorithm, string Issuer, string Audience, TimeProvider Clock)
        {

            DateTime Now=Clock.GetUtcNow().UtcDateTime;

            SecurityTokenDescriptor Descriptor=new SecurityTokenDescriptor
            {

                Issuer=Issuer,
                Audience=Audience,
                IssuedAt=Now,
                NotBefore=Now,
                Expires=Now.AddMinutes(15),
                SigningCredentials=new SigningCredentials(new SymmetricSecurityKey(Key), Algorithm),
                Claims=new Dictionary<string, object> { { "sub", "user-1" } },

            };

            return new JsonWebTokenHandler().CreateToken(Descriptor);

        }// Builds a token that the service did not create (other algorithm, issuer or audience).

        [Fact]
        public async Task ValidTokenGivesTheUserId()
        {

            JwtTokenService Service=new JwtTokenService(GetOptions(), new ManualTimeProvider());

            TokenValidation Validation=await Service.GetValidationAsync(Service.GetAccessToken("user-1"));

            Assert.True(Validation.IsValid);
            Assert.Equal("user-1", Validation.UserId);
            Assert.Null(Validation.Error);

        }// Round trip.

        [Fact]
        public async Task TokenExpiresAfterLifetimePlusClockSkew()
        {

            ManualTimeProvider Clock=new ManualTimeProvider();
            JwtTokenService Service=new JwtTokenService(GetOptions(), Clock);
            string Token=Service.GetAccessToken("user-1");

            Clock.SetAdvance(TimeSpan.FromMinutes(15)+TimeSpan.FromSeconds(20));

            Assert.True((await Service.GetValidationAsync(Token)).IsValid);

            Clock.SetAdvance(TimeSpan.FromSeconds(11));

            Assert.False((await Service.GetValidationAsync(Token)).IsValid);

        }// 15 min + 20 s is still inside the 30 s tolerance, 15 min + 31 s is not.

        [Fact]
        public async Task PayloadChangeWithTheOldSignatureIsRefused()
        {

            JwtTokenService Service=new JwtTokenService(GetOptions(), new ManualTimeProvider());
            string[] Genuine=Service.GetAccessToken("user-1").Split('.');
            string[] Other=Service.GetAccessToken("admin").Split('.');

            string Forged=Other[0]+"."+Other[1]+"."+Genuine[2];

            Assert.False((await Service.GetValidationAsync(Forged)).IsValid);

        }// Someone else's payload cannot reuse a genuine signature.

        [Fact]
        public async Task TokenWithAlgorithmNoneIsRefused()
        {

            ManualTimeProvider Clock=new ManualTimeProvider();
            JwtTokenService Service=new JwtTokenService(GetOptions(), Clock);

            long Expiry=Clock.GetUtcNow().AddMinutes(10).ToUnixTimeSeconds();
            string Header=Base64Url.EncodeToString(Encoding.UTF8.GetBytes("{\"alg\":\"none\",\"typ\":\"JWT\"}"));
            string Payload=Base64Url.EncodeToString(Encoding.UTF8.GetBytes("{\"sub\":\"admin\",\"iss\":\"test-issuer\",\"aud\":\"test-audience\",\"exp\":"+Expiry+"}"));

            Assert.False((await Service.GetValidationAsync(Header+"."+Payload+".")).IsValid);

        }// The classic unsigned token attack.

        [Fact]
        public async Task OtherHmacAlgorithmIsRefusedEvenWithTheRightKey()
        {

            ManualTimeProvider Clock=new ManualTimeProvider();
            JwtTokenService Service=new JwtTokenService(GetOptions(), Clock);

            Assert.True((await Service.GetValidationAsync(GetForeignToken(SecurityAlgorithms.HmacSha256, "test-issuer", "test-audience", Clock))).IsValid);
            Assert.False((await Service.GetValidationAsync(GetForeignToken(SecurityAlgorithms.HmacSha512, "test-issuer", "test-audience", Clock))).IsValid);

        }// Only HS256 is accepted (the first assertion proves the helper itself is sound).

        [Fact]
        public async Task WrongIssuerAudienceOrKeyIsRefused()
        {

            ManualTimeProvider Clock=new ManualTimeProvider();
            JwtTokenService Service=new JwtTokenService(GetOptions(), Clock);
            JwtTokenService OtherKeyService=new JwtTokenService(GetOptions(RandomNumberGenerator.GetBytes(32)), Clock);

            Assert.False((await Service.GetValidationAsync(GetForeignToken(SecurityAlgorithms.HmacSha256, "someone-else", "test-audience", Clock))).IsValid);
            Assert.False((await Service.GetValidationAsync(GetForeignToken(SecurityAlgorithms.HmacSha256, "test-issuer", "another-audience", Clock))).IsValid);
            Assert.False((await Service.GetValidationAsync(OtherKeyService.GetAccessToken("user-1"))).IsValid);

        }// Each check is enforced.

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("garbage")]
        [InlineData("a.b.c")]
        public async Task GarbageIsRefusedWithoutThrowing(string Token)
        {

            JwtTokenService Service=new JwtTokenService(GetOptions(), new ManualTimeProvider());

            Assert.False((await Service.GetValidationAsync(Token)).IsValid);

        }// Any input gives an answer, never an exception.

        [Fact]
        public void ShortSigningKeyIsRejected()
        {

            Assert.Throws<ArgumentException>(()=>new JwtTokenService(GetOptions(new byte[16]), new ManualTimeProvider()));

        }// HS256 needs at least 32 bytes.

        [Fact]
        public void OptionsNeverPrintTheKey()
        {

            Assert.DoesNotContain(Convert.ToBase64String(Key), GetOptions().ToString(), StringComparison.Ordinal);

        }// The key does not leak through logs.

    }

}
