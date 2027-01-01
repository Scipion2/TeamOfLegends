// Result of the validation of an access token.
using System;

namespace AuthKit.Tokens
{

    public sealed class TokenValidation
    {

        public bool IsValid { get; }

        // Identifier of the user (the "sub" claim), or null when the token is not valid.
        public string? UserId { get; }

        // Short reason for the failure, or null when the token is valid.
        public string? Error { get; }

        private TokenValidation(bool IsValid, string? UserId, string? Error)
        {

            this.IsValid=IsValid;
            this.UserId=UserId;
            this.Error=Error;

        }// Use GetValid or GetInvalid.

        public static TokenValidation GetValid(string UserId)
        {

            return new TokenValidation(true, UserId, null);

        }// A valid token of this user.

        public static TokenValidation GetInvalid(string Error)
        {

            return new TokenValidation(false, null, Error);

        }// An invalid token, with the reason.

    }

}
