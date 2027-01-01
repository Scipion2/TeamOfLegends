// A game as kept in the database: a few searchable fields and the raw JSON sent by Riot.
using System;

namespace LolTeam.Client.LocalData
{

    public sealed record StoredMatch(string MatchId, string Platform, DateTimeOffset GameStart, int QueueId, long DurationSeconds, int LinesVersion, string RawJson);

}
