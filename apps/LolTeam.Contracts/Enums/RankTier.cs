// Ranked tier of a player in solo queue. Unranked means that the player has no ranked entry in that queue.
using System;

namespace LolTeam.Contracts.Enums
{

    public enum RankTier
    {

        Unranked,
        Iron,
        Bronze,
        Silver,
        Gold,
        Platinum,
        Emerald,
        Diamond,
        Master,
        Grandmaster,
        Challenger,

    }

}
