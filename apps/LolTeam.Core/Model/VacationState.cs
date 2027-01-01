// Vacation mode of the captain. A cycle starts with the vacation and lasts until it ends, lapses or reaches its renewal limit.
using System;

namespace LolTeam.Core.Model
{

    public sealed record VacationState(bool IsActive, DateTimeOffset? CycleStartedAt, DateTimeOffset? PeriodEndsAt, int RenewalCount, DateTimeOffset? LastEndedAt)
    {

        public static VacationState None { get; }=new VacationState(false, null, null, 0, null);

    }

}
