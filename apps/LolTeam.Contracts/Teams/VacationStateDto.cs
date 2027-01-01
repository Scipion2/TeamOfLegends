// Vacation mode of the captain.
using System;

namespace LolTeam.Contracts.Teams
{

    public sealed record VacationStateDto(bool IsActive, DateTimeOffset? CycleStartedAt, DateTimeOffset? PeriodEndsAt, int RenewalCount, DateTimeOffset? LastEndedAt);

}
