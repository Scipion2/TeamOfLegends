// Tests of the statistic formulas, with values computed by hand.
using System;
using LolTeam.Stats.Metrics;
using Xunit;

namespace LolTeam.Stats.Tests
{

    public sealed class GameMetricsTests
    {

        [Fact]
        public void KdaIsKillsPlusAssistsOverDeaths()
        {

            Assert.Equal(9.0, GameMetrics.GetKda(8, 2, 10), 6);
            Assert.Equal(1.25, GameMetrics.GetKda(2, 4, 3), 6);

        }// (8 + 10) / 2 = 9 and (2 + 3) / 4 = 1.25.

        [Fact]
        public void KdaWithoutDeathIsKillsPlusAssists()
        {

            Assert.Equal(10.0, GameMetrics.GetKda(4, 0, 6), 6);
            Assert.Equal(0.0, GameMetrics.GetKda(0, 0, 0), 6);

        }// No division by zero.

        [Fact]
        public void PerMinuteValuesUseTheDuration()
        {

            Assert.Equal(10.0, GameMetrics.GetCreepScorePerMinute(300, 1800), 6);
            Assert.Equal(500.0, GameMetrics.GetGoldPerMinute(15000, 1800), 6);
            Assert.Equal(800.0, GameMetrics.GetDamagePerMinute(24000, 1800), 6);
            Assert.Equal(1.5, GameMetrics.GetVisionScorePerMinute(45, 1800), 6);

        }// 30 minutes.

        [Fact]
        public void PerMinuteValuesAreZeroWithoutDuration()
        {

            Assert.Equal(0.0, GameMetrics.GetGoldPerMinute(1000, 0), 6);
            Assert.Equal(0.0, GameMetrics.GetCreepScorePerMinute(100, -5), 6);

        }// No division by zero.

        [Fact]
        public void SharesAreZeroWithoutATotal()
        {

            Assert.Equal(0.5, GameMetrics.GetKillParticipation(5, 5, 20), 6);
            Assert.Equal(0.25, GameMetrics.GetDamageShare(20000, 80000), 6);
            Assert.Equal(0.2, GameMetrics.GetGoldShare(12000, 60000), 6);
            Assert.Equal(0.0, GameMetrics.GetKillParticipation(5, 5, 0), 6);
            Assert.Equal(0.0, GameMetrics.GetDamageShare(1, 0), 6);

        }// Part over total.

    }

}
