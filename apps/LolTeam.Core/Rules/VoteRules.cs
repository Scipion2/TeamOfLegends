// Captain vote: one candidate, electorate frozen at opening (active members except the captain), elected with more than half of it.
using System;
using System.Collections.Generic;
using System.Linq;
using LolTeam.Core.Model;

namespace LolTeam.Core.Rules
{

    public sealed class VoteRules
    {

        private readonly TeamRulesOptions Options;
        private readonly ActivityRules Activity;
        private readonly CaptainRules Captaincy;

        public VoteRules(TeamRulesOptions? Options=null)
        {

            this.Options=Options??new TeamRulesOptions();
            this.Activity=new ActivityRules(this.Options);
            this.Captaincy=new CaptainRules(this.Options);

        }// Stores the options.

        public RuleResult<Team> SetVoteOpened(Team Team, string OpenerPuuid, string CandidatePuuid, DateTimeOffset Now)
        {

            if(Team.OpenVote is not null)
                return RuleResults.GetFailure<Team>(RuleError.VoteAlreadyOpen);

            if(!Captaincy.IsCaptainVoteAllowed(Team, Now))
                return RuleResults.GetFailure<Team>(RuleError.VoteNotAllowed);

            if(!GetIsMember(Team, CandidatePuuid))
                return RuleResults.GetFailure<Team>(RuleError.CandidateUnknown);

            if(CandidatePuuid==Team.CaptainPuuid)
                return RuleResults.GetFailure<Team>(RuleError.VoteNotAllowed);

            List<string> Electorate=GetElectorate(Team, Now);

            if(!Electorate.Contains(OpenerPuuid))
                return RuleResults.GetFailure<Team>(RuleError.VoteNotAllowed);

            CaptainVote Vote=new CaptainVote(CandidatePuuid, OpenerPuuid, Now, Now+Options.VoteDuration, Electorate, new List<Ballot>());

            return RuleResults.GetSuccess<Team>(Team with { OpenVote=Vote });

        }// Opens a vote for the candidate and freezes the electorate.

        public RuleResult<Team> SetBallotCast(Team Team, string VoterPuuid, bool IsYes, DateTimeOffset Now)
        {

            CaptainVote? Vote=Team.OpenVote;

            if(Vote is null)
                return RuleResults.GetFailure<Team>(RuleError.NoOpenVote);

            if(Now>=Vote.ClosesAt)
                return RuleResults.GetFailure<Team>(RuleError.VoteClosed);

            if(!Vote.ElectorateSnapshot.Contains(VoterPuuid))
                return RuleResults.GetFailure<Team>(RuleError.BallotNotAllowed);

            for(int Index=0; Index<Vote.Ballots.Count; Index++)
            {

                if(Vote.Ballots[Index].VoterPuuid==VoterPuuid)
                    return RuleResults.GetFailure<Team>(RuleError.AlreadyVoted);

            }

            List<Ballot> Ballots=new List<Ballot>(Vote.Ballots)
            {

                new Ballot(VoterPuuid, IsYes, Now),

            };

            return RuleResults.GetSuccess<Team>(Team with { OpenVote=Vote with { Ballots=Ballots } });

        }// Records one yes or no vote; a voter cannot change it.

        public VoteOutcome GetVoteOutcome(Team Team, DateTimeOffset Now)
        {

            CaptainVote? Vote=Team.OpenVote;

            if(Vote is null)
                return VoteOutcome.Cancelled;

            TeamMember? Captain=CaptainRules.GetCaptain(Team);

            // The captain connected again after the vote opened.
            if(Captain is not null && Captain.LastActiveAt>Vote.OpenedAt)
                return VoteOutcome.Cancelled;

            int Electorate=Vote.ElectorateSnapshot.Count;
            int YesCount=0;
            int NoCount=0;

            for(int Index=0; Index<Vote.Ballots.Count; Index++)
            {

                if(Vote.Ballots[Index].IsYes)
                    YesCount++;
                else
                    NoCount++;

            }

            // More than half: with 4 voters, 2 yes is not enough, 3 is.
            if(YesCount*2>Electorate)
                return VoteOutcome.Elected;

            // Even if every remaining voter said yes, the majority cannot be reached: rejected (a tie is a rejection).
            if((Electorate-NoCount)*2<=Electorate)
                return VoteOutcome.Rejected;

            return Now<Vote.ClosesAt ? VoteOutcome.Pending : VoteOutcome.Expired;

        }// Current state of the open vote (Cancelled when there is no open vote).

        public VoteResolution SetVoteResolved(Team Team, DateTimeOffset Now)
        {

            VoteOutcome Outcome=GetVoteOutcome(Team, Now);

            if(Team.OpenVote is null || Outcome==VoteOutcome.Pending)
                return new VoteResolution(Team, Outcome);

            if(Outcome==VoteOutcome.Elected)
                return new VoteResolution(Team with { CaptainPuuid=Team.OpenVote.CandidatePuuid, OpenVote=null }, Outcome);

            return new VoteResolution(Team with { OpenVote=null }, Outcome);

        }// Applies the outcome: an elected candidate becomes captain; any ended vote is closed.

        private List<string> GetElectorate(Team Team, DateTimeOffset Now)
        {

            List<string> Electorate=new List<string>();
            IReadOnlyList<TeamMember> Active=Activity.GetActiveMembers(Team, Now);

            for(int Index=0; Index<Active.Count; Index++)
            {

                if(Active[Index].Puuid!=Team.CaptainPuuid)
                    Electorate.Add(Active[Index].Puuid);

            }

            return Electorate;

        }// Active members except the captain.

        private static bool GetIsMember(Team Team, string Puuid)
        {

            for(int Index=0; Index<Team.Members.Count; Index++)
            {

                if(Team.Members[Index].Puuid==Puuid)
                    return true;

            }

            return false;

        }// True when the PUUID belongs to a member.

    }

}
