// Distribution of the games per champion or per player, for pie charts: the biggest entries first, the rest gathered in one "others" slice.
using System;
using System.Collections.Generic;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;

namespace LolTeam.Stats.Aggregation
{

    public sealed class StatsShares
    {

        private readonly StatsAggregator Aggregator=new StatsAggregator();

        public IReadOnlyList<ShareSlice> GetSharesByChampion(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter, int MaxSlices)
        {

            return GetSlices(Aggregator.GetAggregatesByChampion(Lines, Filter), MaxSlices);

        }// Games per champion, at most MaxSlices slices (the last one may be "others").

        public IReadOnlyList<ShareSlice> GetSharesByPlayer(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter, int MaxSlices)
        {

            return GetSlices(Aggregator.GetAggregatesByPlayer(Lines, Filter), MaxSlices);

        }// Games per player, at most MaxSlices slices (the last one may be "others").

        private static List<ShareSlice> GetSlices(IReadOnlyDictionary<string, AggregateStats> Totals, int MaxSlices)
        {

            List<ShareSlice> All=new List<ShareSlice>();
            List<KeyValuePair<string, AggregateStats>> Entries=new List<KeyValuePair<string, AggregateStats>>(Totals);

            for(int Index=0; Index<Entries.Count; Index++)
                All.Add(new ShareSlice(Entries[Index].Key, Entries[Index].Value.Games, false));

            // Most games first; equal counts are ordered by key so that the result never changes between runs.
            All.Sort((Left, Right)=>Left.Games!=Right.Games ? Right.Games.CompareTo(Left.Games) : string.CompareOrdinal(Left.Key, Right.Key));

            if(All.Count<=MaxSlices)
                return All;

            List<ShareSlice> Slices=All.GetRange(0, MaxSlices-1);
            int Others=0;

            for(int Index=MaxSlices-1; Index<All.Count; Index++)
                Others+=All[Index].Games;

            Slices.Add(new ShareSlice(string.Empty, Others, true));

            return Slices;

        }// Sorts the entries and gathers the smallest ones in a single "others" slice.

    }

}
