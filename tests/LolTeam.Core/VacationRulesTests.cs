// Tests of the vacation mode: 21 days, 2 renewals (63 days), 30 days of cooldown.
using System;
using LolTeam.Core.Model;
using LolTeam.Core.Rules;
using LolTeam.Core.Tests.Support;
using Xunit;

namespace LolTeam.Core.Tests
{

    public sealed class VacationRulesTests
    {

        private readonly VacationRules Rules=new VacationRules();

        [Fact]
        public void OnlyTheCaptainCanStartAVacation()
        {

            Assert.Equal(RuleError.NotCaptain, Rules.SetVacationStarted(TestData.GetFullTeam(), "p1", TestData.Now).Error);

        }// Other members cannot.

        [Fact]
        public void StartingGivesTwentyOneDays()
        {

            Team Team=Rules.SetVacationStarted(TestData.GetFullTeam(), "cap", TestData.Now).Value!;

            Assert.True(Team.Vacation.IsActive);
            Assert.Equal(TestData.Now.AddDays(21), Team.Vacation.PeriodEndsAt);
            Assert.True(Rules.IsVacationActive(Team, TestData.Now.AddDays(21).AddSeconds(-1)));
            Assert.False(Rules.IsVacationActive(Team, TestData.Now.AddDays(21)));

        }// The period ends exactly 21 days later.

        [Fact]
        public void StartingTwiceIsRefused()
        {

            Team Team=Rules.SetVacationStarted(TestData.GetFullTeam(), "cap", TestData.Now).Value!;

            Assert.Equal(RuleError.VacationActive, Rules.SetVacationStarted(Team, "cap", TestData.Now.AddDays(1)).Error);

        }// Already on vacation.

        [Fact]
        public void TwoRenewalsReachSixtyThreeDaysThenTheLimitIsReached()
        {

            Team Team=Rules.SetVacationStarted(TestData.GetFullTeam(), "cap", TestData.Now).Value!;

            Team=Rules.SetVacationRenewed(Team, "cap", TestData.Now.AddDays(20)).Value!;
            Team=Rules.SetVacationRenewed(Team, "cap", TestData.Now.AddDays(41)).Value!;

            Assert.Equal(TestData.Now.AddDays(63), Team.Vacation.PeriodEndsAt);
            Assert.Equal(2, Team.Vacation.RenewalCount);
            Assert.Equal(RuleError.VacationLimitReached, Rules.SetVacationRenewed(Team, "cap", TestData.Now.AddDays(62)).Error);

        }// 21 + 21 + 21 days: 9 weeks at most.

        [Fact]
        public void RenewalAfterThePeriodLapsedIsRefused()
        {

            Team Team=Rules.SetVacationStarted(TestData.GetFullTeam(), "cap", TestData.Now).Value!;

            Assert.Equal(RuleError.VacationNotActive, Rules.SetVacationRenewed(Team, "cap", TestData.Now.AddDays(21)).Error);

        }// A renewal must be asked before the end of the period.

        [Fact]
        public void EndingEarlyStartsTheCooldown()
        {

            Team Team=Rules.SetVacationStarted(TestData.GetFullTeam(), "cap", TestData.Now).Value!;
            DateTimeOffset EndMoment=TestData.Now.AddDays(5);

            Team=Rules.SetVacationEnded(Team, "cap", EndMoment).Value!;

            Assert.False(Team.Vacation.IsActive);
            Assert.Equal(RuleError.VacationCooldown, Rules.SetVacationStarted(Team, "cap", EndMoment.AddDays(30).AddSeconds(-1)).Error);
            Assert.True(Rules.SetVacationStarted(Team, "cap", EndMoment.AddDays(30)).IsSuccess);

        }// Thirty days, exactly, after the end.

        [Fact]
        public void EndingWithoutVacationIsRefused()
        {

            Assert.Equal(RuleError.VacationNotActive, Rules.SetVacationEnded(TestData.GetFullTeam(), "cap", TestData.Now).Error);

        }// Nothing to end.

        [Fact]
        public void LapsedVacationStartsTheCooldownAtTheEndOfItsLastPeriod()
        {

            Team Team=Rules.SetVacationStarted(TestData.GetFullTeam(), "cap", TestData.Now).Value!;
            DateTimeOffset EndOfPeriod=TestData.Now.AddDays(21);

            Assert.Equal(EndOfPeriod.AddDays(30), Rules.GetCooldownEnd(Team, EndOfPeriod.AddDays(1)));
            Assert.Equal(RuleError.VacationCooldown, Rules.SetVacationStarted(Team, "cap", EndOfPeriod.AddDays(30).AddSeconds(-1)).Error);
            Assert.True(Rules.SetVacationStarted(Team, "cap", EndOfPeriod.AddDays(30)).IsSuccess);

        }// Nobody has to end a vacation by hand.

    }

}
