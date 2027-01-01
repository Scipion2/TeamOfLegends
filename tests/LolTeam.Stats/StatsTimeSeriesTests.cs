// Tests of the week-by-week statistic, with weeks and values computed by hand.
using System;
using System.Collections.Generic;
using LolTeam.Stats.Aggregation;
using LolTeam.Stats.Catalog;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;
using LolTeam.Stats.Tests.Support;
using Xunit;

namespace LolTeam.Stats.Tests
{

    public sealed class StatsTimeSeriesTests
    {

        private readonly StatsTimeSeries Series=new StatsTimeSeries();
        private readonly StatDefinition Games=StatCatalog.GetById("games")!;
        private readonly StatDefinition WinRate=StatCatalog.GetById("winRate")!;

        // Friday 1 January 2027 is in the week of Monday 28 December 2026; Tuesday 5 January is in the week of Monday 4 January; 19 January is two weeks later.
        private static List<PlayerGameLine> GetLines()
        {

            PlayerGameLine First=LineData.GetLine();

            return new List<PlayerGameLine>
            {

                First,
                First with { MatchId="M2", GameStart=LineData.Start.AddDays(4), Win=false },
                First with { MatchId="M3", GameStart=LineData.Start.AddDays(5), Win=true },
                First with { MatchId="M4", GameStart=LineData.Start.AddDays(18), Win=true },

            };

        }// Four games: one in the first week, two in the second, one two weeks after.

        [Fact]
        public void EachWeekWithGamesGivesOnePointInDateOrder()
        {

            IReadOnlyList<TimePoint> Points=Series.GetPointsByWeek(GetLines(), new StatsFilter(), Games, TimeZoneInfo.Utc);

            Assert.Equal(3, Points.Count);
            Assert.Equal(new DateTime(2026, 12, 28), Points[0].WeekStart);
            Assert.Equal(new DateTime(2027, 1, 4), Points[1].WeekStart);
            Assert.Equal(new DateTime(2027, 1, 18), Points[2].WeekStart);
            Assert.Equal(1.0, Points[0].Value);
            Assert.Equal(2.0, Points[1].Value);
            Assert.Equal(1.0, Points[2].Value);

        }// The week of 11 January has no game and gives no point.

        [Fact]
        public void TheValueIsComputedOnTheWeekOnly()
        {

            IReadOnlyList<TimePoint> Points=Series.GetPointsByWeek(GetLines(), new StatsFilter(), WinRate, TimeZoneInfo.Utc);

            Assert.Equal(1.0, Points[0].Value);
            Assert.Equal(0.5, Points[1].Value);
            Assert.Equal(2, Points[1].Games);

        }// Second week: one win and one loss.

        [Fact]
        public void TheFilterIsApplied()
        {

            StatsFilter Filter=new StatsFilter { From=LineData.Start.AddDays(3) };

            IReadOnlyList<TimePoint> Points=Series.GetPointsByWeek(GetLines(), Filter, Games, TimeZoneInfo.Utc);

            Assert.Equal(2, Points.Count);
            Assert.Equal(new DateTime(2027, 1, 4), Points[0].WeekStart);

        }// The game of the first week is before the start date.

        [Fact]
        public void TheWeekStartsOnMondayInTheGivenZone()
        {

            TimeZoneInfo Zone=TimeZoneInfo.CreateCustomTimeZone("Plus10", TimeSpan.FromHours(10), "Plus10", "Plus10");
            PlayerGameLine Line=LineData.GetLine() with { GameStart=new DateTimeOffset(2027, 1, 3, 20, 0, 0, TimeSpan.Zero) };

            IReadOnlyList<TimePoint> Utc=Series.GetPointsByWeek(new List<PlayerGameLine> { Line }, new StatsFilter(), Games, TimeZoneInfo.Utc);
            IReadOnlyList<TimePoint> Ahead=Series.GetPointsByWeek(new List<PlayerGameLine> { Line }, new StatsFilter(), Games, Zone);

            Assert.Equal(new DateTime(2026, 12, 28), Utc[0].WeekStart);
            Assert.Equal(new DateTime(2027, 1, 4), Ahead[0].WeekStart);

        }// Sunday 20:00 UTC is already Monday morning ten hours ahead.

        [Fact]
        public void NoLineGivesNoPoint()
        {

            Assert.Empty(Series.GetPointsByWeek(new List<PlayerGameLine>(), new StatsFilter(), Games, TimeZoneInfo.Utc));

        }// Nothing to plot.

    }

}
