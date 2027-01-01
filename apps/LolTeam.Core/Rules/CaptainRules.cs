// Rules of the captaincy: transfer, inactivity delay, and whether a vote may be opened.
using System;
using LolTeam.Core.Model;

namespace LolTeam.Core.Rules
{

    public sealed class CaptainRules
    {

        private readonly TeamRulesOptions Options;
        private readonly VacationRules Vacations;

        public CaptainRules(TeamRulesOptions? Options=null)
        {

            this.Options=Options??new TeamRulesOptions();
            this.Vacations=new VacationRules(this.Options);

        }// Stores the options.

        public RuleResult<Team> SetCaptainTransfer(Team Team, string FromPuuid, string ToPuuid)
        {

            if(Team.CaptainPuuid!=FromPuuid)
                return RuleResults.GetFailure<Team>(RuleError.NotCaptain);

            if(!GetIsMember(Team, ToPuuid))
                return RuleResults.GetFailure<Team>(RuleError.MemberUnknown);

            return RuleResults.GetSuccess<Team>(Team with { CaptainPuuid=ToPuuid });

        }// The captain hands the captaincy to another member.

        public TimeSpan GetInactivityDelay(Team Team, DateTimeOffset Now)
        {

            DateTimeOffset? CooldownEnd=Vacations.GetCooldownEnd(Team, Now);

            if(CooldownEnd is not null && Now<CooldownEnd.Value)
                return Options.ReducedInactivityDelay;

            return Options.CaptainInactivityDelay;

        }// 7 days during the month that follows a vacation, otherwise 14 days.

        public bool IsCaptainVoteAllowed(Team Team, DateTimeOffset Now)
        {

            TeamMember? Captain=GetCaptain(Team);

            if(Captain is null || Vacations.IsVacationActive(Team, Now))
                return false;

            return Now-Captain.LastActiveAt>=GetInactivityDelay(Team, Now);

        }// True when the captain is inactive for at least the delay and not on vacation.

        public static TeamMember? GetCaptain(Team Team)
        {

            for(int Index=0; Index<Team.Members.Count; Index++)
            {

                if(Team.Members[Index].Puuid==Team.CaptainPuuid)
                    return Team.Members[Index];

            }

            return null;

        }// The member who is captain, or null.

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
