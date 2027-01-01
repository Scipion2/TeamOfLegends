// A game as returned by Riot match-v5 (useful subset).
using System;

namespace LolTeam.Contracts.Riot
{

    public sealed record MatchDto
    {

        public MatchMetadataDto Metadata { get; init; }=new MatchMetadataDto();
        public MatchInfoDto Info { get; init; }=new MatchInfoDto();

    }

}
