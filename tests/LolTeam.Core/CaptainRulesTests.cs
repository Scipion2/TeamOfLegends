// Tests of the captaincy: transfer, inactivity delay (14 days, or 7 during the month after a vacation).
using System;
using LolTeam.Core.Model;
using LolTeam.Core.Rules;
using LolTeam.Core.Tests.Support;
using Xunit;

namespace LolTeam.Core.Tests
{

    public sealed class CaptainRulesTests
    {

        private readonly CaptainRules Rules=new CaptainRules();

        [Fact]
        public void TransferNeedsTheCaptainAndAKnownMember()
        {

            Team Team=TestData.GetFullTeam();

            Assert.Equal(RuleError.NotCaptain, Rules.SetCaptainTransfer(Team, "p1", "p2").Error);
            Assert.Equal(RuleError.MemberUnknown, Rules.SetCaptainTransfer(Team, "cap", "nobody").Error);
            Assert.Equal("p2", Rules.SetCaptainTransfer(Team, "cap", "p2").Value!.CaptainPuuid);

        }// Three cases.

        [Theory]
        [InlineData(13, false)]
        [InlineData(14, true)]
        [InlineData(20, true)]
        public void VoteIsAllowedAfterFourteenDaysOfInactivity(int DaysInactive, bool Expected)
        {

            Team Team=TestData.GetFullTeam(TestData.Now.AddDays(-DaysInactive));

            Assert.Equal(Expected, Rules.IsCaptainVoteAllowed(Team, TestData.Now));

        }// Exactly 14 days is enough.

        [Fact]
        public void VoteIsNotAllowedDuringAVacation()
        {

            VacationRules Vacations=new VacationRules();
            Team Team=Vacations.SetVacationStarted(TestData.GetFullTeam(TestData.Now.AddDays(-20)), "cap", TestData.Now).Value!;

            Assert.False(Rules.IsCaptainVoteAllowed(Team, TestData.Now.AddDays(1)));

        }// The captain announced an absence.

        [Fact]
        public void ReducedDelayAppliesForTheWholeMonthAfterAVacation()
        {

            VacationRules Vacations=new VacationRules();
            Team Team=Vacations.SetVacationStarted(TestData.GetFullTeam(), "cap", TestData.Now).Value!;
            DateTimeOffset EndMoment=TestData.Now.AddDays(5);

            Team=Vacations.SetVacationEnded(Team, "cap", EndMoment).Value!;
            Team=Team with { Members=new TeamMember[] { TestData.GetMember("cap", null, 0, EndMoment.AddDays(-1)), TestData.GetMember("p1", null, 0, EndMoment) } };

            Assert.Equal(TimeSpan.FromDays(7), Rules.GetInactivityDelay(Team, EndMoment.AddDays(29)));
            Assert.Equal(TimeSpan.FromDays(14), Rules.GetInactivityDelay(Team, EndMoment.AddDays(30)));
            Assert.True(Rules.IsCaptainVoteAllowed(Team, EndMoment.AddDays(8)));

        }// 7 days until 30 days after the end, then 14 days again.

        [Fact]
        public void LongerDelayReturnsAfterTheCooldown()
        {

            VacationRules Vacations=new VacationRules();
            Team Team=Vacations.SetVacationStarted(TestData.GetFullTeam(), "cap", TestData.Now).Value!;
            DateTimeOffset EndMoment=TestData.Now.AddDays(5);

            Team=Vacations.SetVacationEnded(Team, "cap", EndMoment).Value!;
            Team=Team with { Members=new TeamMember[] { TestData.GetMember("cap", null, 0, EndMoment.AddDays(30).AddDays(-10)) } };

            Assert.False(Rules.IsCaptainVoteAllowed(Team, EndMoment.AddDays(30)));

        }// After the month, ten days of inactivity are not enough any more.

    }

}
