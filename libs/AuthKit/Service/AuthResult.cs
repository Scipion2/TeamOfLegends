// Result of an authentication operation: tokens on success, an error otherwise.
using System;

namespace AuthKit.Service
{

    public sealed class AuthResult
    {

        public bool IsSuccess { get; }
        public string? UserId { get; }
        public string? AccessToken { get; }
        public string? RefreshToken { get; }
        public AuthError? Error { get; }

        private AuthResult(bool IsSuccess, string? UserId, string? AccessToken, string? RefreshToken, AuthError? Error)
        {

            this.IsSuccess=IsSuccess;
            this.UserId=UserId;
            this.AccessToken=AccessToken;
            this.RefreshToken=RefreshToken;
            this.Error=Error;

        }// Use GetSuccess or GetFailure.

        public static AuthResult GetSuccess(string UserId, string AccessToken, string RefreshToken)
        {

            return new AuthResult(true, UserId, AccessToken, RefreshToken, null);

        }// A success carrying both tokens.

        public static AuthResult GetFailure(AuthError Error)
        {

            return new AuthResult(false, null, null, null, Error);

        }// A failure with its reason.

        public override string ToString()
        {

            return IsSuccess ? "AuthResult(Success)" : "AuthResult("+Error+")";

        }// Never prints a token.

    }

}
