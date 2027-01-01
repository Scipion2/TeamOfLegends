// Creates and validates HS256 JWT access tokens (claims: sub, jti, iat, nbf, exp, iss, aud). The algorithm is imposed at validation, so "alg: none" and other algorithms are refused.
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using AuthKit.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AuthKit.Tokens
{

    public sealed class JwtTokenService : ITokenService
    {

        private readonly JwtOptions Options;
        private readonly TimeProvider Time;
        private readonly JsonWebTokenHandler Handler=new JsonWebTokenHandler();
        private readonly SymmetricSecurityKey SigningKey;
        private readonly TokenValidationParameters ValidationParameters;

        public JwtTokenService(JwtOptions Options, TimeProvider? Time=null)
        {

            if(Options.SigningKey.Length<JwtOptions.MinimumKeySize)
                throw new ArgumentException("The signing key must hold at least "+JwtOptions.MinimumKeySize+" bytes.", nameof(Options));

            this.Options=Options;
            this.Time=Time??TimeProvider.System;
            this.SigningKey=new SymmetricSecurityKey(Options.SigningKey);

            this.ValidationParameters=new TokenValidationParameters
            {

                ValidateIssuer=true,
                ValidIssuer=Options.Issuer,
                ValidateAudience=true,
                ValidAudience=Options.Audience,
                ValidateIssuerSigningKey=true,
                IssuerSigningKey=SigningKey,
                RequireSignedTokens=true,
                RequireExpirationTime=true,
                ValidateLifetime=true,

                // Only HS256 is accepted, whatever the token header says.
                ValidAlgorithms=new List<string> { SecurityAlgorithms.HmacSha256 },

                // The lifetime is checked with the injected clock (and the configured skew), so that tests control time.
                LifetimeValidator=GetIsLifetimeValid,

            };

        }// Checks the key size and prepares the validation rules.

        public string GetAccessToken(string UserId)
        {

            DateTime Now=Time.GetUtcNow().UtcDateTime;

            SecurityTokenDescriptor Descriptor=new SecurityTokenDescriptor
            {

                Issuer=Options.Issuer,
                Audience=Options.Audience,
                IssuedAt=Now,
                NotBefore=Now,
                Expires=Now+Options.AccessLifetime,
                SigningCredentials=new SigningCredentials(SigningKey, SecurityAlgorithms.HmacSha256),
                Claims=new Dictionary<string, object>
                {

                    { JwtRegisteredClaimNames.Sub, UserId },
                    { JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N") },

                },

            };

            return Handler.CreateToken(Descriptor);

        }// Signs a token that expires after the configured lifetime.

        public async Task<TokenValidation> GetValidationAsync(string AccessToken)
        {

            if(string.IsNullOrWhiteSpace(AccessToken))
                return TokenValidation.GetInvalid("Empty token.");

            try
            {

                TokenValidationResult Result=await Handler.ValidateTokenAsync(AccessToken, ValidationParameters).ConfigureAwait(false);

                if(!Result.IsValid)
                    return TokenValidation.GetInvalid(Result.Exception?.GetType().Name??"Invalid token.");

                string? UserId=(Result.SecurityToken as JsonWebToken)?.Subject;

                if(string.IsNullOrEmpty(UserId))
                    return TokenValidation.GetInvalid("Missing subject.");

                return TokenValidation.GetValid(UserId);

            }
            catch(Exception Error) when(Error is SecurityTokenException || Error is ArgumentException || Error is FormatException || Error is CryptographicException)
            {

                return TokenValidation.GetInvalid(Error.GetType().Name);

            }

        }// Validates the token; the reason of a failure is a short type name, never the token content.

        private bool GetIsLifetimeValid(DateTime? NotBefore, DateTime? Expires, SecurityToken Token, TokenValidationParameters Parameters)
        {

            if(Expires is null)
                return false;

            DateTime Now=Time.GetUtcNow().UtcDateTime;

            if(NotBefore is not null && NotBefore.Value-Options.ClockSkew>Now)
                return false;

            return Expires.Value+Options.ClockSkew>Now;

        }// Not before minus the skew, expiry plus the skew.

    }

}
