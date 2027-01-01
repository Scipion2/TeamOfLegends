// Selection of the lines to count. A null set means "no restriction". From is included, To is excluded.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;

namespace LolTeam.Stats.Filters
{

    public sealed record StatsFilter
    {

        public DateTimeOffset? From { get; init; }
        public DateTimeOffset? To { get; init; }
        public IReadOnlySet<QueueKind>? QueueKinds { get; init; }
        public IReadOnlySet<string>? Puuids { get; init; }
        public IReadOnlySet<GamePosition>? Positions { get; init; }
        public IReadOnlySet<int>? ChampionIds { get; init; }
        public SubstituteDisplay SubstituteDisplay { get; init; }=SubstituteDisplay.All;

        // Remakes are not real games: excluded unless asked.
        public bool IncludeRemakes { get; init; }

    }

}
