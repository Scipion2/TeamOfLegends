// Tests of the Wilson interval, against values computed by hand.
using System;
using LolTeam.Stats.Aggregation;
using Xunit;

namespace LolTeam.Stats.Tests
{

    public sealed class WinRateIntervalTests
    {

        [Fact]
        public void FiveWinsInTenGamesGivesTheKnownInterval()
        {

            WinRateInterval Interval=WinRateInterval.GetWilsonInterval(5, 10);

            Assert.Equal(0.2366, Interval.Lower, 3);
            Assert.Equal(0.7634, Interval.Upper, 3);

        }// 95 percent: 23.7 % to 76.3 %.

        [Fact]
        public void ExtremeResultsStayInsideZeroAndOne()
        {

            WinRateInterval NoWin=WinRateInterval.GetWilsonInterval(0, 10);
            WinRateInterval AllWins=WinRateInterval.GetWilsonInterval(10, 10);

            Assert.Equal(0.0, NoWin.Lower, 6);
            Assert.Equal(0.2775, NoWin.Upper, 3);
            Assert.Equal(1.0, AllWins.Upper, 6);
            Assert.Equal(0.7225, AllWins.Lower, 3);

        }// 0 of 10 is not "exactly 0 %".

        [Fact]
        public void NoGameMeansNothingIsKnown()
        {

            Assert.Equal(new WinRateInterval(0, 1), WinRateInterval.GetWilsonInterval(0, 0));

        }// The whole range.

        [Fact]
        public void HigherConfidenceGivesAWiderInterval()
        {

            WinRateInterval Narrow=WinRateInterval.GetWilsonInterval(30, 60, 0.90);
            WinRateInterval Normal=WinRateInterval.GetWilsonInterval(30, 60, 0.95);
            WinRateInterval Wide=WinRateInterval.GetWilsonInterval(30, 60, 0.99);

            Assert.True(Narrow.Upper-Narrow.Lower<Normal.Upper-Normal.Lower);
            Assert.True(Normal.Upper-Normal.Lower<Wide.Upper-Wide.Lower);

        }// More certainty needs more room.

        [Fact]
        public void InvalidArgumentsAreRejected()
        {

            Assert.Throws<ArgumentOutOfRangeException>(()=>WinRateInterval.GetWilsonInterval(11, 10));
            Assert.Throws<ArgumentOutOfRangeException>(()=>WinRateInterval.GetWilsonInterval(-1, 10));
            Assert.Throws<ArgumentOutOfRangeException>(()=>WinRateInterval.GetWilsonInterval(5, 10, 0.5));

        }// Wins cannot exceed games, and only three confidence levels exist.

    }

}
