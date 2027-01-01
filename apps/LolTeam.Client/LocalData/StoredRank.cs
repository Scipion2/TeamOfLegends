// A solo queue rank as kept in the database, with the moment it was read. An unranked player has the tier Unranked and zero for the other numbers.
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Client.LocalData
{

    public sealed record StoredRank(RankTier Tier, int Division, int LeaguePoints, DateTimeOffset ReadAt);

}
