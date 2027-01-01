// Request to create an account.
using System;

namespace LolTeam.Contracts.Auth
{

    public sealed record RegisterRequest(string Login, string Password);

}
