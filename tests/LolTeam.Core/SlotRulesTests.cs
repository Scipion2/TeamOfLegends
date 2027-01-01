// Tests of the rules of the places of a team.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Core.Model;
using LolTeam.Core.Rules;
using LolTeam.Core.Tests.Support;
using Xunit;

namespace LolTeam.Core.Tests
{

    public sealed class SlotRulesTests
    {

        private readonly SlotRules Rules=new SlotRules();

        [Fact]
        public void CapacitiesAreFiveTwoOneTwo()
        {

            Assert.Equal(5, Rules.GetSlotCapacity(SlotKind.Player));
            Assert.Equal(2, Rules.GetSlotCapacity(SlotKind.Substitute));
            Assert.Equal(1, Rules.GetSlotCapacity(SlotKind.Coach));
            Assert.Equal(2, Rules.GetSlotCapacity(SlotKind.CoCoach));

        }// Ten places in total.

        [Fact]
        public void FreeSlotsListWhatNobodyHolds()
        {

            Team Team=TestData.GetFullTeam();

            Assert.Empty(Rules.GetFreeSlots(Team, SlotKind.Player));
            Assert.Equal(new List<TeamSlot> { new TeamSlot(SlotKind.CoCoach, 0), new TeamSlot(SlotKind.CoCoach, 1) }, Rules.GetFreeSlots(Team, SlotKind.CoCoach));

        }// Players are complete, both co-coach places are free.

        [Fact]
        public void NewMemberJoinsAFreeSlot()
        {

            RuleResult<Team> Result=Rules.SetMemberInSlot(TestData.GetFullTeam(), TestData.GetMember("cc1", null, 0), new TeamSlot(SlotKind.CoCoach, 1));

            Assert.True(Result.IsSuccess);
            Assert.Equal(9, Result.Value!.Members.Count);
            Assert.Equal(new TeamSlot(SlotKind.CoCoach, 1), Result.Value.Members[8].Slot);

        }// A member who was not in the team is added.

        [Fact]
        public void TakenSlotIsRefusedAsFullWhenNoPlaceRemainsInTheKind()
        {

            RuleResult<Team> Result=Rules.SetMemberInSlot(TestData.GetFullTeam(), TestData.GetMember("new", null, 0), new TeamSlot(SlotKind.Player, 2));

            Assert.Equal(RuleError.SlotFull, Result.Error);

        }// Five players already.

        [Fact]
        public void TakenSlotIsRefusedAsOccupiedWhenAnotherPlaceIsFree()
        {

            Team Team=Rules.SetSlotCleared(TestData.GetFullTeam(), new TeamSlot(SlotKind.Player, 4)).Value!;

            RuleResult<Team> Result=Rules.SetMemberInSlot(Team, TestData.GetMember("new", null, 0), new TeamSlot(SlotKind.Player, 2));

            Assert.Equal(RuleError.SlotOccupied, Result.Error);

        }// Place 4 is free but place 2 is not.

        [Theory]
        [InlineData(5)]
        [InlineData(-1)]
        public void SlotIndexOutOfRangeIsRefused(int Index)
        {

            Assert.Equal(RuleError.SlotInvalid, Rules.SetMemberInSlot(TestData.GetFullTeam(), TestData.GetMember("new", null, 0), new TeamSlot(SlotKind.Player, Index)).Error);

        }// Valid indexes are 0 to 4 for players.

        [Fact]
        public void MovingAMemberFreesHisFormerSlot()
        {

            Team Team=TestData.GetFullTeam();

            RuleResult<Team> Result=Rules.SetMemberInSlot(Team, Team.Members[5], new TeamSlot(SlotKind.CoCoach, 0));

            Assert.True(Result.IsSuccess);
            Assert.Equal(8, Result.Value!.Members.Count);
            Assert.Contains(new TeamSlot(SlotKind.Substitute, 0), Rules.GetFreeSlots(Result.Value, SlotKind.Substitute));

        }// s1 leaves substitute place 0 for a co-coach place.

        [Fact]
        public void ClearingASlotKeepsTheMemberWithoutAPlace()
        {

            RuleResult<Team> Result=Rules.SetSlotCleared(TestData.GetFullTeam(), new TeamSlot(SlotKind.Coach, 0));

            Assert.True(Result.IsSuccess);
            Assert.Equal(8, Result.Value!.Members.Count);
            Assert.Null(Result.Value.Members[7].Slot);

        }// The coach stays a member.

        [Fact]
        public void ClearingAnEmptySlotIsRefused()
        {

            Assert.Equal(RuleError.SlotEmpty, Rules.SetSlotCleared(TestData.GetFullTeam(), new TeamSlot(SlotKind.CoCoach, 0)).Error);

        }// Nothing to clear.

    }

}
