// Request to close the session of a refresh token.
using System;

namespace LolTeam.Contracts.Auth
{

    public sealed record LogoutRequest(string RefreshToken);

}
