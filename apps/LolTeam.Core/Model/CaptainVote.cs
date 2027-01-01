// A captain vote. The electorate is frozen when the vote opens; the candidate is one single member.
using System;
using System.Collections.Generic;

namespace LolTeam.Core.Model
{

    public sealed record CaptainVote(string CandidatePuuid, string OpenedBy, DateTimeOffset OpenedAt, DateTimeOffset ClosesAt, IReadOnlyList<string> ElectorateSnapshot, IReadOnlyList<Ballot> Ballots);

}
