// One champion ban (subset of Riot match-v5).
using System;

namespace LolTeam.Contracts.Riot
{

    public sealed record BanDto
    {

        public int ChampionId { get; init; }
        public int PickTurn { get; init; }

    }

}
