// Turns the lines into a list of games, newest first, keeping the games in which at least one line passes the filter.
using System;
using System.Collections.Generic;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;

namespace LolTeam.Stats.Aggregation
{

    public sealed class StatsGames
    {

        private readonly StatsAggregator Aggregator=new StatsAggregator();

        public IReadOnlyList<GameSummary> GetGames(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter)
        {

            List<PlayerGameLine> All=new List<PlayerGameLine>(Lines);
            IReadOnlyList<PlayerGameLine> Kept=Aggregator.GetFilteredLines(All, Filter);
            HashSet<string> Wanted=new HashSet<string>();

            for(int Index=0; Index<Kept.Count; Index++)
                Wanted.Add(Kept[Index].MatchId);

            Dictionary<string, List<PlayerGameLine>> Groups=new Dictionary<string, List<PlayerGameLine>>();

            for(int Index=0; Index<All.Count; Index++)
            {

                if(!Wanted.Contains(All[Index].MatchId))
                    continue;

                if(!Groups.TryGetValue(All[Index].MatchId, out List<PlayerGameLine>? Group))
                {

                    Group=new List<PlayerGameLine>();
                    Groups[All[Index].MatchId]=Group;

                }

                Group.Add(All[Index]);

            }

            List<GameSummary> Games=new List<GameSummary>();
            List<KeyValuePair<string, List<PlayerGameLine>>> Entries=new List<KeyValuePair<string, List<PlayerGameLine>>>(Groups);

            for(int Index=0; Index<Entries.Count; Index++)
                Games.Add(GetSummary(Entries[Index].Key, Entries[Index].Value));

            // Newest first; the identifier breaks ties so that the order never changes between two readings.
            Games.Sort((Left, Right)=>
            {

                int ByDate=Right.GameStart.CompareTo(Left.GameStart);

                return ByDate!=0 ? ByDate : string.CompareOrdinal(Left.MatchId, Right.MatchId);

            });

            return Games;

        }// One summary per game that has at least one line passing the filter, newest first.

        private static GameSummary GetSummary(string MatchId, List<PlayerGameLine> Lines)
        {

            Lines.Sort((Left, Right)=>
            {

                int ByPosition=((int)Left.Position).CompareTo((int)Right.Position);

                return ByPosition!=0 ? ByPosition : string.CompareOrdinal(Left.Puuid, Right.Puuid);

            });

            PlayerGameLine First=Lines[0];

            return new GameSummary
            {

                MatchId=MatchId,
                GameStart=First.GameStart,
                QueueKind=First.QueueKind,
                IsRemake=First.IsRemake,
                Win=First.Win,
                DurationSeconds=First.DurationSeconds,
                Lines=Lines,

            };

        }// The fields of the game are the same on every line, so the first line gives them.

    }

}
