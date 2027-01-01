// A captain vote in progress.
using System;
using System.Collections.Generic;

namespace LolTeam.Contracts.Teams
{

    public sealed record CaptainVoteDto(string CandidatePuuid, string OpenedBy, DateTimeOffset OpenedAt, DateTimeOffset ClosesAt, IReadOnlyList<string> ElectorateSnapshot, IReadOnlyList<BallotDto> Ballots);

}
