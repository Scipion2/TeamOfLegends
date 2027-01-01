// Tests of filters and aggregation, with totals computed by hand.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Aggregation;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;
using LolTeam.Stats.Tests.Support;
using Xunit;

namespace LolTeam.Stats.Tests
{

    public sealed class StatsAggregatorTests
    {

        private readonly StatsAggregator Aggregator=new StatsAggregator();
        private readonly List<PlayerGameLine> Lines=LineData.GetSampleLines();

        [Fact]
        public void DefaultFilterCountsRealGamesOnly()
        {

            AggregateStats Stats=Aggregator.GetAggregate(Lines, new StatsFilter());

            Assert.Equal(3, Stats.Games);
            Assert.Equal(2, Stats.Wins);
            Assert.Equal(1, Stats.Losses);
            Assert.Equal(2.0/3.0, Stats.WinRate, 6);

        }// The remake is left out.

        [Fact]
        public void TotalsAndRatiosAreComputedFromTheTotals()
        {

            AggregateStats Stats=Aggregator.GetAggregate(Lines, new StatsFilter());

            Assert.Equal(14, Stats.Kills);
            Assert.Equal(8, Stats.Deaths);
            Assert.Equal(20, Stats.Assists);
            Assert.Equal(4.25, Stats.Kda, 6);
            Assert.Equal(14.0/3.0, Stats.AverageKills, 6);
            Assert.Equal(34.0/60.0, Stats.KillParticipation, 6);
            Assert.Equal(570.0/(4800.0/60.0), Stats.CreepScorePerMinute, 6);
            Assert.Equal(32000.0/(4800.0/60.0), Stats.GoldPerMinute, 6);
            Assert.Equal(32000.0/155000.0, Stats.GoldShare, 6);

        }// Sums: 14 kills, 8 deaths, 20 assists, 4800 seconds, team kills 60.

        [Fact]
        public void RemakesCanBeIncluded()
        {

            Assert.Equal(4, Aggregator.GetAggregate(Lines, new StatsFilter { IncludeRemakes=true }).Games);

        }// On request.

        [Fact]
        public void SubstituteDisplaySelectsStartersOrSubstitutes()
        {

            Assert.Equal(2, Aggregator.GetAggregate(Lines, new StatsFilter { SubstituteDisplay=SubstituteDisplay.StartersOnly }).Games);
            Assert.Equal(1, Aggregator.GetAggregate(Lines, new StatsFilter { SubstituteDisplay=SubstituteDisplay.SubstitutesOnly }).Games);
            Assert.Equal(3, Aggregator.GetAggregate(Lines, new StatsFilter { SubstituteDisplay=SubstituteDisplay.All }).Games);

        }// p2 was a substitute in one game.

        [Fact]
        public void DateRangeIncludesFromAndTo()
        {

            StatsFilter Filter=new StatsFilter { From=LineData.Start.AddDays(4), To=LineData.Start.AddDays(9) };

            AggregateStats Stats=Aggregator.GetAggregate(Lines, Filter);

            Assert.Equal(2, Stats.Games);
            Assert.Equal(1, Stats.Wins);

        }// The games on day 4 and day 9 are both kept.

        [Fact]
        public void DateRangeExcludesGamesOutsideTheBounds()
        {

            StatsFilter Filter=new StatsFilter { From=LineData.Start.AddDays(4).AddSeconds(1), To=LineData.Start.AddDays(9).AddSeconds(-1) };

            Assert.Equal(0, Aggregator.GetAggregate(Lines, Filter).Games);

        }// One second outside on each side.

        [Fact]
        public void ChampionFilterKeepsOnlyTheNamedChampions()
        {

            StatsFilter Filter=new StatsFilter { ChampionNames=new HashSet<string> { "Garen" } };

            AggregateStats Stats=Aggregator.GetAggregate(Lines, Filter);

            Assert.Equal(1, Stats.Games);
            Assert.Equal(0, Aggregator.GetAggregate(Lines, new StatsFilter { ChampionNames=new HashSet<string> { "garen" } }).Games);

        }// One game on Garen; names are compared exactly, so lower case finds nothing.

        [Fact]
        public void FiltersAreCombined()
        {

            StatsFilter Filter=new StatsFilter
            {

                Puuids=new HashSet<string> { "p1" },
                QueueKinds=new HashSet<QueueKind> { QueueKind.SoloQueue },
                Positions=new HashSet<GamePosition> { GamePosition.Middle },
                ChampionNames=new HashSet<string> { "Ahri" },

            };

            AggregateStats Stats=Aggregator.GetAggregate(Lines, Filter);

            Assert.Equal(1, Stats.Games);
            Assert.Equal(9.0, Stats.Kda, 6);

        }// One game matches all four conditions.

        [Fact]
        public void NoMatchingLineGivesZerosWithoutError()
        {

            AggregateStats Stats=Aggregator.GetAggregate(Lines, new StatsFilter { Puuids=new HashSet<string> { "nobody" } });

            Assert.Equal(0, Stats.Games);
            Assert.Equal(0.0, Stats.WinRate, 6);
            Assert.Equal(0.0, Stats.Kda, 6);
            Assert.Equal(0.0, Stats.GoldPerMinute, 6);
            Assert.Equal(0.0, Stats.KillParticipation, 6);

        }// Empty results are valid.

        [Fact]
        public void EmptyInputGivesZeros()
        {

            Assert.Equal(0, Aggregator.GetAggregate(new List<PlayerGameLine>(), new StatsFilter()).Games);

        }// No game at all.

        [Fact]
        public void SingleLineGivesItsOwnValues()
        {

            AggregateStats Stats=Aggregator.GetAggregate(new List<PlayerGameLine> { LineData.GetLine() }, new StatsFilter());

            Assert.Equal(1, Stats.Games);
            Assert.Equal(1.0, Stats.WinRate, 6);
            Assert.Equal(9.0, Stats.Kda, 6);
            Assert.Equal(0.6, Stats.KillParticipation, 6);
            Assert.Equal(0.25, Stats.DamageShare, 6);

        }// (8 + 10) / 30 = 0.6.

        [Fact]
        public void GroupingByPlayerChampionPositionAndQueue()
        {

            StatsFilter Filter=new StatsFilter();

            IReadOnlyDictionary<string, AggregateStats> ByPlayer=Aggregator.GetAggregatesByPlayer(Lines, Filter);
            IReadOnlyDictionary<string, AggregateStats> ByChampion=Aggregator.GetAggregatesByChampion(Lines, Filter);
            IReadOnlyDictionary<GamePosition, AggregateStats> ByPosition=Aggregator.GetAggregatesByPosition(Lines, Filter);
            IReadOnlyDictionary<QueueKind, AggregateStats> ByQueue=Aggregator.GetAggregatesByQueue(Lines, Filter);

            Assert.Equal(2, ByPlayer["p1"].Games);
            Assert.Equal(1, ByPlayer["p2"].Games);
            Assert.Equal(2, ByChampion["Ahri"].Games);
            Assert.Equal(1, ByChampion["Garen"].Games);
            Assert.Equal(2, ByPosition[GamePosition.Middle].Games);
            Assert.Equal(2, ByQueue[QueueKind.SoloQueue].Games);
            Assert.Equal(1, ByQueue[QueueKind.Flex].Games);
            Assert.False(ByQueue.ContainsKey(QueueKind.Clash));

        }// Groups without any game do not appear.

    }

}
