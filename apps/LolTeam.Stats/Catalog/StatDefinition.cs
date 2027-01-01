// One statistic the interface can show: identifier, group, label key (translated by the client), format and how to read it.
using System;
using LolTeam.Stats.Aggregation;

namespace LolTeam.Stats.Catalog
{

    public sealed record StatDefinition(string Id, StatCategory Category, string LabelKey, StatFormat Format, Func<AggregateStats, double> GetValue);

}
