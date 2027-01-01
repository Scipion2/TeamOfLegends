// Vacation mode of the captain: 3 weeks, renewable twice (9 weeks at most), then at least one month before the next one.
using System;
using LolTeam.Core.Model;

namespace LolTeam.Core.Rules
{

    public sealed class VacationRules
    {

        private readonly TeamRulesOptions Options;

        public VacationRules(TeamRulesOptions? Options=null)
        {

            this.Options=Options??new TeamRulesOptions();

        }// Stores the options.

        public bool IsVacationActive(Team Team, DateTimeOffset Now)
        {

            return Team.Vacation.IsActive && Team.Vacation.PeriodEndsAt is not null && Now<Team.Vacation.PeriodEndsAt.Value;

        }// True while the current period runs (a period that was not renewed lapses by itself).

        public Team GetNormalized(Team Team, DateTimeOffset Now)
        {

            if(Team.Vacation.IsActive && !IsVacationActive(Team, Now))
                return Team with { Vacation=Team.Vacation with { IsActive=false, LastEndedAt=Team.Vacation.PeriodEndsAt } };

            return Team;

        }// Closes a lapsed vacation, recording the end of its last period as its end.

        public DateTimeOffset? GetCooldownEnd(Team Team, DateTimeOffset Now)
        {

            Team Normalized=GetNormalized(Team, Now);

            return Normalized.Vacation.LastEndedAt is null ? null : Normalized.Vacation.LastEndedAt.Value+Options.VacationCooldown;

        }// End of the cooldown that follows the last vacation, or null when there was none.

        public RuleResult<Team> SetVacationStarted(Team Team, string Puuid, DateTimeOffset Now)
        {

            if(Team.CaptainPuuid!=Puuid)
                return RuleResults.GetFailure<Team>(RuleError.NotCaptain);

            Team Normalized=GetNormalized(Team, Now);

            if(Normalized.Vacation.IsActive)
                return RuleResults.GetFailure<Team>(RuleError.VacationActive);

            DateTimeOffset? CooldownEnd=GetCooldownEnd(Normalized, Now);

            if(CooldownEnd is not null && Now<CooldownEnd.Value)
                return RuleResults.GetFailure<Team>(RuleError.VacationCooldown);

            VacationState Started=new VacationState(true, Now, Now+Options.VacationPeriod, 0, Normalized.Vacation.LastEndedAt);

            return RuleResults.GetSuccess<Team>(Normalized with { Vacation=Started });

        }// Starts a cycle of 21 days.

        public RuleResult<Team> SetVacationRenewed(Team Team, string Puuid, DateTimeOffset Now)
        {

            if(Team.CaptainPuuid!=Puuid)
                return RuleResults.GetFailure<Team>(RuleError.NotCaptain);

            if(!IsVacationActive(Team, Now))
                return RuleResults.GetFailure<Team>(RuleError.VacationNotActive);

            if(Team.Vacation.RenewalCount>=Options.VacationMaxRenewals)
                return RuleResults.GetFailure<Team>(RuleError.VacationLimitReached);

            VacationState Renewed=Team.Vacation with { PeriodEndsAt=Team.Vacation.PeriodEndsAt!.Value+Options.VacationPeriod, RenewalCount=Team.Vacation.RenewalCount+1 };

            return RuleResults.GetSuccess<Team>(Team with { Vacation=Renewed });

        }// Adds 21 days to the period that is running (the renewal must be asked before the period ends).

        public RuleResult<Team> SetVacationEnded(Team Team, string Puuid, DateTimeOffset Now)
        {

            if(Team.CaptainPuuid!=Puuid)
                return RuleResults.GetFailure<Team>(RuleError.NotCaptain);

            if(!IsVacationActive(Team, Now))
                return RuleResults.GetFailure<Team>(RuleError.VacationNotActive);

            return RuleResults.GetSuccess<Team>(Team with { Vacation=Team.Vacation with { IsActive=false, LastEndedAt=Now } });

        }// Ends the vacation early; the cooldown starts now.

    }

}
