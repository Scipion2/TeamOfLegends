// One game of the team as the database screen lists it: when, which queue, who won, and the lines of the team players.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;

namespace LolTeam.Stats.Model
{

    public sealed record GameSummary
    {

        public string MatchId { get; init; }=string.Empty;
        public DateTimeOffset GameStart { get; init; }
        public QueueKind QueueKind { get; init; }
        public bool IsRemake { get; init; }
        public bool Win { get; init; }
        public long DurationSeconds { get; init; }

        // Every line of the game (the team players), even those the filter would drop, in lineup order (top to support, then unknown).
        public IReadOnlyList<PlayerGameLine> Lines { get; init; }=Array.Empty<PlayerGameLine>();

    }

}
