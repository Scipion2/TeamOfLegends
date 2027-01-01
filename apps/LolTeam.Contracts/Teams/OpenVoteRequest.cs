// Request to open a captain vote for one candidate.
using System;

namespace LolTeam.Contracts.Teams
{

    public sealed record OpenVoteRequest(string CandidatePuuid);

}
