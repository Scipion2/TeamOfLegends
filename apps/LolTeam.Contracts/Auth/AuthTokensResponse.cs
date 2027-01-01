// Tokens returned after a successful registration, login or refresh.
using System;

namespace LolTeam.Contracts.Auth
{

    public sealed record AuthTokensResponse(string UserId, string AccessToken, string RefreshToken);

}
