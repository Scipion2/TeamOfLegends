// Tests of the recognition of team games and remakes.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Core.Games;
using LolTeam.Core.Model;
using LolTeam.Core.Tests.Support;
using Xunit;

namespace LolTeam.Core.Tests
{

    public sealed class GameEligibilityRulesTests
    {

        private readonly GameEligibilityRules Rules=new GameEligibilityRules();

        private static readonly string[] Opponents=new string[] { "o1", "o2", "o3", "o4", "o5" };

        [Fact]
        public void FivePlayersOnTheBlueSideAreRecognized()
        {

            MatchDto Match=TestData.GetMatch(new string[] { "cap", "p1", "p2", "p3", "p4" }, Opponents);

            TeamParticipation? Participation=Rules.GetParticipation(Match, TestData.GetFullTeam());

            Assert.NotNull(Participation);
            Assert.Equal(TeamSide.Blue, Participation.Side);
            Assert.Equal(5, Participation.StarterPuuids.Count);
            Assert.Empty(Participation.SubstitutePuuids);

        }// The whole blue side is the team.

        [Fact]
        public void SubstituteWhoPlaysIsAcceptedAndMarked()
        {

            MatchDto Match=TestData.GetMatch(new string[] { "cap", "p1", "p2", "p3", "s1" }, Opponents);

            TeamParticipation? Participation=Rules.GetParticipation(Match, TestData.GetFullTeam());

            Assert.NotNull(Participation);
            Assert.Equal(4, Participation.StarterPuuids.Count);
            Assert.Equal(new List<string> { "s1" }, Participation.SubstitutePuuids);

        }// Four starters and one substitute.

        [Fact]
        public void TeamOnTheRedSideIsRecognized()
        {

            MatchDto Match=TestData.GetMatch(Opponents, new string[] { "cap", "p1", "p2", "p3", "p4" });

            Assert.Equal(TeamSide.Red, Rules.GetParticipation(Match, TestData.GetFullTeam())!.Side);

        }// Side is read from the participants.

        [Fact]
        public void FourMembersAreNotEnough()
        {

            MatchDto Match=TestData.GetMatch(new string[] { "cap", "p1", "p2", "p3", "outsider" }, Opponents);

            Assert.Null(Rules.GetParticipation(Match, TestData.GetFullTeam()));

        }// A stand-in from outside the team.

        [Fact]
        public void CoachDoesNotCountAsAPlayer()
        {

            MatchDto Match=TestData.GetMatch(new string[] { "cap", "p1", "p2", "p3", "c1" }, Opponents);

            Assert.Null(Rules.GetParticipation(Match, TestData.GetFullTeam()));

        }// Coaches do not play.

        [Fact]
        public void TeamMembersSplitOverBothSidesAreRefused()
        {

            MatchDto Match=TestData.GetMatch(new string[] { "cap", "p1", "p2", "o1", "o2" }, new string[] { "p3", "p4", "o3", "o4", "o5" });

            Assert.Null(Rules.GetParticipation(Match, TestData.GetFullTeam()));

        }// Not a team game.

        [Fact]
        public void GameWithoutAnyMemberIsRefused()
        {

            Assert.Null(Rules.GetParticipation(TestData.GetMatch(new string[] { "a", "b", "c", "d", "e" }, Opponents), TestData.GetFullTeam()));

        }// Nobody from the team.

        [Theory]
        [InlineData(299, false, true)]
        [InlineData(300, false, false)]
        [InlineData(1800, false, false)]
        [InlineData(1800, true, true)]
        public void RemakeIsAShortGameOrAnEarlySurrender(long Seconds, bool IsEarlySurrender, bool Expected)
        {

            MatchDto Match=TestData.GetMatch(new string[] { "a" }, new string[] { "b" }, Seconds, IsEarlySurrender);

            Assert.Equal(Expected, Rules.IsRemake(Match));

        }// Under 5 minutes, or surrender before the allowed time.

    }

}
