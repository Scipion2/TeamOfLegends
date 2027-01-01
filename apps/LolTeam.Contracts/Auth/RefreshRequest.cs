// Request to exchange a refresh token for a new pair of tokens.
using System;

namespace LolTeam.Contracts.Auth
{

    public sealed record RefreshRequest(string RefreshToken);

}
