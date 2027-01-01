// Request to start the vacation mode (or to renew it while it runs).
using System;

namespace LolTeam.Contracts.Teams
{

    public sealed record StartVacationRequest(bool IsRenewal);

}
