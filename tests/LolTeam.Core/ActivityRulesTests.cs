// Tests of the activity of members.
using System;
using LolTeam.Contracts.Enums;
using LolTeam.Core.Model;
using LolTeam.Core.Rules;
using LolTeam.Core.Tests.Support;
using Xunit;

namespace LolTeam.Core.Tests
{

    public sealed class ActivityRulesTests
    {

        private readonly ActivityRules Rules=new ActivityRules();

        [Theory]
        [InlineData(13, true)]
        [InlineData(14, true)]
        [InlineData(15, false)]
        public void MemberIsActiveWithinFourteenDays(int DaysAgo, bool Expected)
        {

            TeamMember Member=TestData.GetMember("p", SlotKind.Player, 0, TestData.Now.AddDays(-DaysAgo));

            Assert.Equal(Expected, Rules.IsMemberActive(Member, TestData.Now));

        }// Exactly 14 days still counts as active.

        [Fact]
        public void OneSecondBeyondTheLimitIsInactive()
        {

            TeamMember Member=TestData.GetMember("p", SlotKind.Player, 0, TestData.Now.AddDays(-14).AddSeconds(-1));

            Assert.False(Rules.IsMemberActive(Member, TestData.Now));

        }// The boundary is exact.

        [Fact]
        public void ActiveMembersAreFiltered()
        {

            Team Team=TestData.GetFullTeam(TestData.Now.AddDays(-30));

            Assert.Equal(7, Rules.GetActiveMembers(Team, TestData.Now).Count);

        }// The captain is inactive, the seven others are active.

    }

}
