// When the automatic collection runs: at the start and at the end of each day (local time), and how long to wait after a failed attempt.
using System;

namespace LolTeam.Client.Services.Collection
{

    public sealed record ScheduleOptions
    {

        public TimeSpan StartOfDay { get; init; }=TimeSpan.FromHours(6);

        public TimeSpan EndOfDay { get; init; }=TimeSpan.FromHours(23);

        public TimeSpan RetryDelay { get; init; }=TimeSpan.FromMinutes(30);

    }

}
