// One opponent of a stored game: where he stood in the lineup, the champion he played and his rank when it was read. Rank is null when it was not read (old game, or read failed for good).
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Client.LocalData
{

    public sealed record StoredOpponent(int Slot, GamePosition Position, string ChampionName, StoredRank? Rank);

}
