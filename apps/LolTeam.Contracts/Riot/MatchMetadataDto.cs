// Identifier and participants of a game (subset of Riot match-v5).
using System;
using System.Collections.Generic;

namespace LolTeam.Contracts.Riot
{

    public sealed record MatchMetadataDto
    {

        public string MatchId { get; init; }=string.Empty;

        // PUUIDs of the ten participants.
        public IReadOnlyList<string> Participants { get; init; }=Array.Empty<string>();

    }

}
