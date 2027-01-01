// Computes a statistic week by week: one point per week that has at least one game, in date order. Weeks without games give no point.
using System;
using System.Collections.Generic;
using LolTeam.Stats.Catalog;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;

namespace LolTeam.Stats.Aggregation
{

    public sealed class StatsTimeSeries
    {

        private readonly StatsAggregator Aggregator=new StatsAggregator();

        public IReadOnlyList<TimePoint> GetPointsByWeek(IEnumerable<PlayerGameLine> Lines, StatsFilter Filter, StatDefinition Statistic, TimeZoneInfo Zone)
        {

            IReadOnlyList<PlayerGameLine> Kept=Aggregator.GetFilteredLines(Lines, Filter);
            Dictionary<DateTime, List<PlayerGameLine>> Weeks=new Dictionary<DateTime, List<PlayerGameLine>>();

            for(int Index=0; Index<Kept.Count; Index++)
            {

                DateTime WeekStart=GetWeekStart(Kept[Index].GameStart, Zone);

                if(!Weeks.TryGetValue(WeekStart, out List<PlayerGameLine>? Week))
                {

                    Week=new List<PlayerGameLine>();
                    Weeks[WeekStart]=Week;

                }

                Week.Add(Kept[Index]);

            }

            // The lines are already filtered: the second filter must keep everything, remakes included.
            StatsFilter KeepAll=new StatsFilter { IncludeRemakes=true };
            List<TimePoint> Points=new List<TimePoint>();
            List<KeyValuePair<DateTime, List<PlayerGameLine>>> Entries=new List<KeyValuePair<DateTime, List<PlayerGameLine>>>(Weeks);

            for(int Index=0; Index<Entries.Count; Index++)
            {

                AggregateStats Total=Aggregator.GetAggregate(Entries[Index].Value, KeepAll);
                Points.Add(new TimePoint(Entries[Index].Key, Statistic.GetValue(Total), Total.Games));

            }

            Points.Sort((Left, Right)=>Left.WeekStart.CompareTo(Right.WeekStart));

            return Points;

        }// One point per week with games, oldest first.

        private static DateTime GetWeekStart(DateTimeOffset Moment, TimeZoneInfo Zone)
        {

            DateTime Local=TimeZoneInfo.ConvertTime(Moment, Zone).DateTime;
            int DaysSinceMonday=((int)Local.DayOfWeek+6)%7;

            return Local.Date.AddDays(-DaysSinceMonday);

        }// Monday (00:00) of the week that contains the moment, in the given time zone.

    }

}
