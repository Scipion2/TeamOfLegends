// Conversions between the exchanged objects (Contracts) and the business model (Core).
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Teams;
using LolTeam.Core.Model;

namespace LolTeam.Core.Mapping
{

    public static class TeamMapper
    {

        public static Team GetTeam(TeamDto Dto)
        {

            List<TeamMember> Members=new List<TeamMember>();

            for(int Index=0; Index<Dto.Members.Count; Index++)
            {

                TeamMemberDto Member=Dto.Members[Index];
                TeamSlot? Slot=Member.Slot is null ? null : new TeamSlot(Member.Slot.Kind, Member.Slot.Index);

                Members.Add(new TeamMember(Member.Puuid, Member.GameName, Member.TagLine, Slot, Member.JoinedAt, Member.LastActiveAt, Member.IsSoloQueueOptIn));

            }

            VacationStateDto Vacation=Dto.Vacation;

            return new Team(
                Dto.Id,
                Dto.Name,
                Dto.CreatedAt,
                Dto.CaptainPuuid,
                Members,
                new VacationState(Vacation.IsActive, Vacation.CycleStartedAt, Vacation.PeriodEndsAt, Vacation.RenewalCount, Vacation.LastEndedAt),
                Dto.OpenVote is null ? null : GetVote(Dto.OpenVote));

        }// Converts a team received from the server.

        public static TeamDto GetTeamDto(Team Team)
        {

            List<TeamMemberDto> Members=new List<TeamMemberDto>();

            for(int Index=0; Index<Team.Members.Count; Index++)
            {

                TeamMember Member=Team.Members[Index];
                SlotDto? Slot=Member.Slot is null ? null : new SlotDto(Member.Slot.Kind, Member.Slot.Index);

                Members.Add(new TeamMemberDto(Member.Puuid, Member.GameName, Member.TagLine, Slot, Member.JoinedAt, Member.LastActiveAt, Member.IsSoloQueueOptIn));

            }

            VacationState Vacation=Team.Vacation;

            return new TeamDto(
                Team.Id,
                Team.Name,
                Team.CreatedAt,
                Team.CaptainPuuid,
                Members,
                new VacationStateDto(Vacation.IsActive, Vacation.CycleStartedAt, Vacation.PeriodEndsAt, Vacation.RenewalCount, Vacation.LastEndedAt),
                Team.OpenVote is null ? null : GetVoteDto(Team.OpenVote));

        }// Converts a team to send it to the server.

        private static CaptainVote GetVote(CaptainVoteDto Dto)
        {

            List<Ballot> Ballots=new List<Ballot>();

            for(int Index=0; Index<Dto.Ballots.Count; Index++)
                Ballots.Add(new Ballot(Dto.Ballots[Index].VoterPuuid, Dto.Ballots[Index].IsYes, Dto.Ballots[Index].CastAt));

            return new CaptainVote(Dto.CandidatePuuid, Dto.OpenedBy, Dto.OpenedAt, Dto.ClosesAt, new List<string>(Dto.ElectorateSnapshot), Ballots);

        }// Converts a vote received from the server.

        private static CaptainVoteDto GetVoteDto(CaptainVote Vote)
        {

            List<BallotDto> Ballots=new List<BallotDto>();

            for(int Index=0; Index<Vote.Ballots.Count; Index++)
                Ballots.Add(new BallotDto(Vote.Ballots[Index].VoterPuuid, Vote.Ballots[Index].IsYes, Vote.Ballots[Index].CastAt));

            return new CaptainVoteDto(Vote.CandidatePuuid, Vote.OpenedBy, Vote.OpenedAt, Vote.ClosesAt, new List<string>(Vote.ElectorateSnapshot), Ballots);

        }// Converts a vote to send it to the server.

    }

}
