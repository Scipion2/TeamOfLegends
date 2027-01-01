// Solo queue rank of a player, read by the server from Riot (league-v4) at the moment of the request. Division is 1 (best) to 4 inside a tier, and 0 for Master and above or when unranked.
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Contracts.Riot
{

    public sealed record SoloRankResponse(RankTier Tier, int Division, int LeaguePoints);

}
