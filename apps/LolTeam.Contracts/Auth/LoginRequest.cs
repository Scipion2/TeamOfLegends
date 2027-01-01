// Request to sign in.
using System;

namespace LolTeam.Contracts.Auth
{

    public sealed record LoginRequest(string Login, string Password);

}
