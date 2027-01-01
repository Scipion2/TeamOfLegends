// Numbers used by the team rules, with their default values.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;

namespace LolTeam.Core.Rules
{

    public sealed record TeamRulesOptions
    {

        // Inactivity of the captain after which a vote may be opened.
        public TimeSpan CaptainInactivityDelay { get; init; }=TimeSpan.FromDays(14);

        // Shorter delay that applies during the whole cooldown that follows a vacation.
        public TimeSpan ReducedInactivityDelay { get; init; }=TimeSpan.FromDays(7);

        // A member is active when connected within this duration.
        public TimeSpan ActiveMemberWindow { get; init; }=TimeSpan.FromDays(14);

        // Duration of a vacation period (and of each renewal).
        public TimeSpan VacationPeriod { get; init; }=TimeSpan.FromDays(21);

        public int VacationMaxRenewals { get; init; }=2;

        // Minimum time between the end of a vacation and the start of the next one.
        public TimeSpan VacationCooldown { get; init; }=TimeSpan.FromDays(30);

        public TimeSpan VoteDuration { get; init; }=TimeSpan.FromDays(7);

        // A game shorter than this is a remake.
        public TimeSpan RemakeMaxDuration { get; init; }=TimeSpan.FromMinutes(5);

        // Number of places of each kind: 5 players, 2 substitutes, 1 coach, 2 co-coaches.
        public IReadOnlyDictionary<SlotKind, int> SlotCapacities { get; init; }=new Dictionary<SlotKind, int>
        {

            { SlotKind.Player, 5 },
            { SlotKind.Substitute, 2 },
            { SlotKind.Coach, 1 },
            { SlotKind.CoCoach, 2 },

        };

    }

}
