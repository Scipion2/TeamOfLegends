// Filters lines and adds them up, as one total or grouped by player, champion, position or queue.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;

namespace LolTeam.Stats.Aggregation
{

    public sealed class StatsAggregator
    {

        public IReadOnlyList<PlayerGameLine> GetFilteredLines(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter)
        {

            List<PlayerGameLine> All=new List<PlayerGameLine>(Lines);
            List<PlayerGameLine> Kept=new List<PlayerGameLine>();

            for(int Index=0; Index<All.Count; Index++)
            {

                if(GetIsKept(All[Index], Filter))
                    Kept.Add(All[Index]);

            }

            return Kept;

        }// Lines that pass every condition of the filter.

        public AggregateStats GetAggregate(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter)
        {

            return GetTotal(GetFilteredLines(Lines, Filter));

        }// Total of the lines that pass the filter.

        public IReadOnlyDictionary<string, AggregateStats> GetAggregatesByPlayer(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter)
        {

            return GetGrouped(Lines, Filter, Line=>Line.Puuid);

        }// One total per player.

        public IReadOnlyDictionary<string, AggregateStats> GetAggregatesByChampion(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter)
        {

            return GetGrouped(Lines, Filter, Line=>Line.ChampionName);

        }// One total per champion (by the champion name stored in the lines).

        public IReadOnlyDictionary<GamePosition, AggregateStats> GetAggregatesByPosition(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter)
        {

            return GetGrouped(Lines, Filter, Line=>Line.Position);

        }// One total per position.

        public IReadOnlyDictionary<QueueKind, AggregateStats> GetAggregatesByQueue(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter)
        {

            return GetGrouped(Lines, Filter, Line=>Line.QueueKind);

        }// One total per queue kind.

        private Dictionary<TKey, AggregateStats> GetGrouped<TKey>(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter, Func<PlayerGameLine, TKey> KeySelector) where TKey : notnull
        {

            IReadOnlyList<PlayerGameLine> Kept=GetFilteredLines(Lines, Filter);
            Dictionary<TKey, List<PlayerGameLine>> Groups=new Dictionary<TKey, List<PlayerGameLine>>();

            for(int Index=0; Index<Kept.Count; Index++)
            {

                TKey Key=KeySelector(Kept[Index]);

                if(!Groups.TryGetValue(Key, out List<PlayerGameLine>? Group))
                {

                    Group=new List<PlayerGameLine>();
                    Groups[Key]=Group;

                }

                Group.Add(Kept[Index]);

            }

            Dictionary<TKey, AggregateStats> Totals=new Dictionary<TKey, AggregateStats>();
            List<KeyValuePair<TKey, List<PlayerGameLine>>> Entries=new List<KeyValuePair<TKey, List<PlayerGameLine>>>(Groups);

            for(int Index=0; Index<Entries.Count; Index++)
                Totals[Entries[Index].Key]=GetTotal(Entries[Index].Value);

            return Totals;

        }// Groups the filtered lines by key and totals each group.

        private static bool GetIsKept(PlayerGameLine Line, StatsFilter Filter)
        {

            if(Filter.From is not null && Line.GameStart<Filter.From.Value)
                return false;

            if(Filter.To is not null && Line.GameStart>Filter.To.Value)
                return false;

            if(Filter.QueueKinds is not null && !Filter.QueueKinds.Contains(Line.QueueKind))
                return false;

            if(Filter.Puuids is not null && !Filter.Puuids.Contains(Line.Puuid))
                return false;

            if(Filter.Positions is not null && !Filter.Positions.Contains(Line.Position))
                return false;

            if(Filter.ChampionNames is not null && !Filter.ChampionNames.Contains(Line.ChampionName))
                return false;

            if(Filter.SubstituteDisplay==SubstituteDisplay.StartersOnly && Line.IsSubstitute)
                return false;

            if(Filter.SubstituteDisplay==SubstituteDisplay.SubstitutesOnly && !Line.IsSubstitute)
                return false;

            return Filter.IncludeRemakes || !Line.IsRemake;

        }// True when the line passes every condition.

        private static AggregateStats GetTotal(IReadOnlyList<PlayerGameLine> Lines)
        {

            int Wins=0;
            long Duration=0;
            long Kills=0;
            long Deaths=0;
            long Assists=0;
            long CreepScore=0;
            long Gold=0;
            long Damage=0;
            long Vision=0;
            long TeamKills=0;
            long TeamGold=0;
            long TeamDamage=0;

            for(int Index=0; Index<Lines.Count; Index++)
            {

                PlayerGameLine Line=Lines[Index];

                if(Line.Win)
                    Wins++;

                Duration+=Line.DurationSeconds;
                Kills+=Line.Kills;
                Deaths+=Line.Deaths;
                Assists+=Line.Assists;
                CreepScore+=Line.CreepScore;
                Gold+=Line.Gold;
                Damage+=Line.DamageToChampions;
                Vision+=Line.VisionScore;
                TeamKills+=Line.TeamKills;
                TeamGold+=Line.TeamGold;
                TeamDamage+=Line.TeamDamage;

            }

            return new AggregateStats
            {

                Games=Lines.Count,
                Wins=Wins,
                DurationSeconds=Duration,
                Kills=Kills,
                Deaths=Deaths,
                Assists=Assists,
                CreepScore=CreepScore,
                Gold=Gold,
                DamageToChampions=Damage,
                VisionScore=Vision,
                TeamKills=TeamKills,
                TeamGold=TeamGold,
                TeamDamage=TeamDamage,

            };

        }// Adds the lines up.

    }

}
