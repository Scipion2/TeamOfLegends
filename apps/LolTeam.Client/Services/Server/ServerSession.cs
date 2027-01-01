// Tokens of the current sign-in. They live in memory only (version 0.1): closing the application signs the user out.
using System;
using LolTeam.Contracts.Auth;

namespace LolTeam.Client.Services.Server
{

    public sealed class ServerSession
    {

        public string? UserId { get; private set; }

        public string? AccessToken { get; private set; }

        public string? RefreshToken { get; private set; }

        public bool IsSignedIn
        {

            get
            {

                return AccessToken is not null;

            }

        }// True when a sign-in succeeded and was not closed.

        public void SetTokens(AuthTokensResponse Tokens)
        {

            UserId=Tokens.UserId;
            AccessToken=Tokens.AccessToken;
            RefreshToken=Tokens.RefreshToken;

        }// Keeps the tokens returned by the server.

        public void SetCleared()
        {

            UserId=null;
            AccessToken=null;
            RefreshToken=null;

        }// Forgets everything (sign-out, or a refresh the server refused).

    }

}
