// Tests of the captain vote: opening, ballots, majority (a tie is a rejection), cancellation, resolution.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Core.Model;
using LolTeam.Core.Rules;
using LolTeam.Core.Tests.Support;
using Xunit;

namespace LolTeam.Core.Tests
{

    public sealed class VoteRulesTests
    {

        private readonly VoteRules Rules=new VoteRules();

        // Captain inactive for 15 days; the four other players are active, so the electorate is p1 to p4.
        private static Team GetTeamWithInactiveCaptain()
        {

            List<TeamMember> Members=new List<TeamMember>
            {

                TestData.GetMember("cap", SlotKind.Player, 0, TestData.Now.AddDays(-15)),
                TestData.GetMember("p1", SlotKind.Player, 1),
                TestData.GetMember("p2", SlotKind.Player, 2),
                TestData.GetMember("p3", SlotKind.Player, 3),
                TestData.GetMember("p4", SlotKind.Player, 4),

            };

            return new Team("t", "Team", TestData.Now.AddDays(-100), "cap", Members, VacationState.None, null);

        }// The usual situation of a vote.

        private Team GetOpenVote()
        {

            return Rules.SetVoteOpened(GetTeamWithInactiveCaptain(), "p1", "p2", TestData.Now).Value!;

        }// A vote for p2, opened by p1.

        private Team GetVoteWith(int YesCount, int NoCount)
        {

            Team Team=GetOpenVote();
            string[] Voters=new string[] { "p1", "p2", "p3", "p4" };

            for(int Index=0; Index<YesCount+NoCount; Index++)
                Team=Rules.SetBallotCast(Team, Voters[Index], Index<YesCount, TestData.Now.AddHours(1)).Value!;

            return Team;

        }// A vote where the first voters said yes and the next ones said no.

        [Fact]
        public void OpeningFreezesTheElectorateWithoutTheCaptain()
        {

            CaptainVote Vote=GetOpenVote().OpenVote!;

            Assert.Equal(new List<string> { "p1", "p2", "p3", "p4" }, Vote.ElectorateSnapshot);
            Assert.Equal("p2", Vote.CandidatePuuid);
            Assert.Equal(TestData.Now.AddDays(7), Vote.ClosesAt);

        }// Four voters, seven days.

        [Fact]
        public void InactiveMembersAreNotInTheElectorate()
        {

            Team Team=GetTeamWithInactiveCaptain();
            List<TeamMember> Members=new List<TeamMember>(Team.Members);

            Members[4]=Members[4] with { LastActiveAt=TestData.Now.AddDays(-20) };

            CaptainVote Vote=Rules.SetVoteOpened(Team with { Members=Members }, "p1", "p2", TestData.Now).Value!.OpenVote!;

            Assert.Equal(3, Vote.ElectorateSnapshot.Count);
            Assert.DoesNotContain("p4", Vote.ElectorateSnapshot);

        }// p4 has not connected for 20 days.

        [Fact]
        public void OpeningIsRefusedWhenTheCaptainIsActive()
        {

            Assert.Equal(RuleError.VoteNotAllowed, Rules.SetVoteOpened(TestData.GetFullTeam(), "p1", "p2", TestData.Now).Error);

        }// The captain connected yesterday.

        [Fact]
        public void OpeningChecksOpenerCandidateAndExistingVote()
        {

            Team Team=GetTeamWithInactiveCaptain();

            Assert.Equal(RuleError.VoteNotAllowed, Rules.SetVoteOpened(Team, "cap", "p2", TestData.Now).Error);
            Assert.Equal(RuleError.VoteNotAllowed, Rules.SetVoteOpened(Team, "outsider", "p2", TestData.Now).Error);
            Assert.Equal(RuleError.CandidateUnknown, Rules.SetVoteOpened(Team, "p1", "outsider", TestData.Now).Error);
            Assert.Equal(RuleError.VoteNotAllowed, Rules.SetVoteOpened(Team, "p1", "cap", TestData.Now).Error);
            Assert.Equal(RuleError.VoteAlreadyOpen, Rules.SetVoteOpened(GetOpenVote(), "p3", "p4", TestData.Now).Error);

        }// Each refusal has its own error.

        [Fact]
        public void BallotChecksVoteElectorateAndRepeatedVote()
        {

            Team Open=GetOpenVote();

            Assert.Equal(RuleError.NoOpenVote, Rules.SetBallotCast(GetTeamWithInactiveCaptain(), "p1", true, TestData.Now).Error);
            Assert.Equal(RuleError.BallotNotAllowed, Rules.SetBallotCast(Open, "cap", true, TestData.Now).Error);
            Assert.Equal(RuleError.VoteClosed, Rules.SetBallotCast(Open, "p1", true, TestData.Now.AddDays(7)).Error);

            Team Voted=Rules.SetBallotCast(Open, "p1", true, TestData.Now).Value!;

            Assert.Equal(RuleError.AlreadyVoted, Rules.SetBallotCast(Voted, "p1", false, TestData.Now).Error);

        }// One ballot per voter, inside the period.

        [Fact]
        public void MoreThanHalfElectsTheCandidate()
        {

            Assert.Equal(VoteOutcome.Elected, Rules.GetVoteOutcome(GetVoteWith(3, 0), TestData.Now.AddHours(2)));

        }// 3 of 4 is more than half, decided before the end.

        [Fact]
        public void ExactlyHalfIsNotAMajority()
        {

            Assert.Equal(VoteOutcome.Pending, Rules.GetVoteOutcome(GetVoteWith(2, 0), TestData.Now.AddHours(2)));
            Assert.Equal(VoteOutcome.Expired, Rules.GetVoteOutcome(GetVoteWith(2, 0), TestData.Now.AddDays(7)));

        }// 2 of 4 is not enough, and without certain rejection the vote expires.

        [Fact]
        public void TieIsARejection()
        {

            Assert.Equal(VoteOutcome.Rejected, Rules.GetVoteOutcome(GetVoteWith(2, 2), TestData.Now.AddHours(2)));

        }// 2 yes and 2 no: the majority can no longer be reached.

        [Fact]
        public void EnoughNoVotesRejectEarly()
        {

            Assert.Equal(VoteOutcome.Rejected, Rules.GetVoteOutcome(GetVoteWith(0, 2), TestData.Now.AddHours(2)));
            Assert.Equal(VoteOutcome.Pending, Rules.GetVoteOutcome(GetVoteWith(1, 1), TestData.Now.AddHours(2)));

        }// 2 no of 4: at most 2 yes are possible, which is not enough.

        [Fact]
        public void CaptainReturningCancelsTheVote()
        {

            Team Team=GetVoteWith(3, 0);
            List<TeamMember> Members=new List<TeamMember>(Team.Members);

            Members[0]=Members[0] with { LastActiveAt=TestData.Now.AddHours(3) };

            Team Returned=Team with { Members=Members };
            VoteResolution Resolution=Rules.SetVoteResolved(Returned, TestData.Now.AddHours(4));

            Assert.Equal(VoteOutcome.Cancelled, Resolution.Outcome);
            Assert.Null(Resolution.Team.OpenVote);
            Assert.Equal("cap", Resolution.Team.CaptainPuuid);

        }// The captain is back: nobody is elected, even with 3 yes.

        [Fact]
        public void ResolutionMakesTheCandidateCaptainAndClosesTheVote()
        {

            VoteResolution Resolution=Rules.SetVoteResolved(GetVoteWith(3, 1), TestData.Now.AddHours(2));

            Assert.Equal(VoteOutcome.Elected, Resolution.Outcome);
            Assert.Equal("p2", Resolution.Team.CaptainPuuid);
            Assert.Null(Resolution.Team.OpenVote);

        }// p2 becomes captain.

        [Fact]
        public void PendingVoteIsLeftUntouchedAndRejectedVoteKeepsTheCaptain()
        {

            Team Pending=GetVoteWith(1, 0);

            Assert.Same(Pending, Rules.SetVoteResolved(Pending, TestData.Now.AddHours(2)).Team);

            VoteResolution Rejected=Rules.SetVoteResolved(GetVoteWith(1, 3), TestData.Now.AddHours(2));

            Assert.Equal(VoteOutcome.Rejected, Rejected.Outcome);
            Assert.Equal("cap", Rejected.Team.CaptainPuuid);
            Assert.Null(Rejected.Team.OpenVote);

        }// No replacement without a majority.

    }

}
