// Builders of teams and games shared by the tests.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Core.Model;

namespace LolTeam.Core.Tests.Support
{

    internal static class TestData
    {

        public static readonly DateTimeOffset Now=new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero);

        public static TeamMember GetMember(string Puuid, SlotKind? Kind, int Index, DateTimeOffset? LastActiveAt=null)
        {

            TeamSlot? Slot=Kind is null ? null : new TeamSlot(Kind.Value, Index);

            return new TeamMember(Puuid, "Name "+Puuid, "EUW", Slot, Now.AddDays(-100), LastActiveAt??Now.AddDays(-1), false);

        }// A member, active since yesterday unless told otherwise.

        // Captain "cap" and players p1 to p4 (places 0 to 4), substitutes s1 and s2, coach c1, everyone active since yesterday.
        public static Team GetFullTeam(DateTimeOffset? CaptainLastActiveAt=null)
        {

            List<TeamMember> Members=new List<TeamMember>
            {

                GetMember("cap", SlotKind.Player, 0, CaptainLastActiveAt),
                GetMember("p1", SlotKind.Player, 1),
                GetMember("p2", SlotKind.Player, 2),
                GetMember("p3", SlotKind.Player, 3),
                GetMember("p4", SlotKind.Player, 4),
                GetMember("s1", SlotKind.Substitute, 0),
                GetMember("s2", SlotKind.Substitute, 1),
                GetMember("c1", SlotKind.Coach, 0),

            };

            return new Team("team-1", "Les Tests", Now.AddDays(-100), "cap", Members, VacationState.None, null);

        }// The reference team of most tests.

        public static ParticipantDto GetParticipant(string Puuid, int TeamId, bool IsEarlySurrender=false)
        {

            return new ParticipantDto { Puuid=Puuid, TeamId=TeamId, GameEndedInEarlySurrender=IsEarlySurrender };

        }// A participant with only what the eligibility rules read.

        public static MatchDto GetMatch(IReadOnlyList<string> BluePuuids, IReadOnlyList<string> RedPuuids, long DurationSeconds=1800, bool IsEarlySurrender=false)
        {

            List<ParticipantDto> Participants=new List<ParticipantDto>();

            for(int Index=0; Index<BluePuuids.Count; Index++)
                Participants.Add(GetParticipant(BluePuuids[Index], 100, IsEarlySurrender));

            for(int Index=0; Index<RedPuuids.Count; Index++)
                Participants.Add(GetParticipant(RedPuuids[Index], 200, IsEarlySurrender));

            return new MatchDto { Info=new MatchInfoDto { GameDuration=DurationSeconds, QueueId=420, Participants=Participants } };

        }// A game with the given participants on each side.

    }

}
