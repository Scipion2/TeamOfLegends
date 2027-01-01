// Result and bans of one side of a game (subset of Riot match-v5).
using System;
using System.Collections.Generic;

namespace LolTeam.Contracts.Riot
{

    public sealed record MatchTeamDto
    {

        // 100 (blue) or 200 (red).
        public int TeamId { get; init; }
        public bool Win { get; init; }
        public IReadOnlyList<BanDto> Bans { get; init; }=Array.Empty<BanDto>();

    }

}
