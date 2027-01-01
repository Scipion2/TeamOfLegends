// Error body returned by the server.
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Contracts.Teams
{

    public sealed record ApiErrorResponse(ApiErrorCode Code, string Message);

}
