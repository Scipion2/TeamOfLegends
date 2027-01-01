// Parameters of the list of game identifiers of one player (same meaning as in Riot match-v5).
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Client.Services.Server
{

    // StartTime and EndTime are included; QueueId is null for every queue; Count is 1 to 100.
    public sealed record MatchIdsQuery(string Puuid, PlatformRoute Platform, DateTimeOffset StartTime, DateTimeOffset EndTime, int? QueueId, int StartIndex, int Count);

}
