// Builders of games and teams shared by the collection tests.
using System;
using System.Collections.Generic;
using System.Text.Json;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Json;
using LolTeam.Contracts.Riot;
using LolTeam.Contracts.Teams;

namespace LolTeam.Client.Tests.Support
{

    internal static class MatchData
    {

        public static readonly DateTimeOffset TeamCreatedAt=new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

        // Team: players p1..p5 (places 0 to 4), substitute s1, coach c1.
        public static TeamDto GetTeam(bool SoloQueueOptInForP1=false)
        {

            List<TeamMemberDto> Members=new List<TeamMemberDto>();

            for(int Index=1; Index<=5; Index++)
                Members.Add(new TeamMemberDto("p"+Index, "Player"+Index, "EUW", new SlotDto(SlotKind.Player, Index-1), TeamCreatedAt, TeamCreatedAt, Index==1 && SoloQueueOptInForP1));

            Members.Add(new TeamMemberDto("s1", "Sub", "EUW", new SlotDto(SlotKind.Substitute, 0), TeamCreatedAt, TeamCreatedAt, false));
            Members.Add(new TeamMemberDto("c1", "Coach", "EUW", new SlotDto(SlotKind.Coach, 0), TeamCreatedAt, TeamCreatedAt, false));

            return new TeamDto("T1", "Team", TeamCreatedAt, "p1", Members, new VacationStateDto(false, null, null, 0, null), null);

        }// Five players, one substitute, one coach.

        // The five players of the team on the blue side against five opponents.
        public static string GetMatchJson(string MatchId, int QueueId, string[]? BluePuuids=null, long DurationSeconds=1800)
        {

            string[] Blue=BluePuuids??new string[] { "p1", "p2", "p3", "p4", "p5" };
            List<ParticipantDto> Participants=new List<ParticipantDto>();

            for(int Index=0; Index<5; Index++)
                Participants.Add(new ParticipantDto { Puuid=Blue[Index], TeamId=100, TeamPosition="MIDDLE", ChampionId=10+Index, ChampionName="Champ"+Index, Win=true, Kills=Index+1, Deaths=1, Assists=2, GoldEarned=10000, TotalDamageDealtToChampions=20000 });

            for(int Index=0; Index<5; Index++)
                Participants.Add(new ParticipantDto { Puuid="o"+Index, TeamId=200, TeamPosition="TOP", ChampionId=50+Index, ChampionName="Enemy"+Index });

            MatchDto Match=new MatchDto
            {

                Metadata=new MatchMetadataDto { MatchId=MatchId },
                Info=new MatchInfoDto { GameCreation=1798848000000, GameDuration=DurationSeconds, QueueId=QueueId, Participants=Participants },

            };

            return JsonSerializer.Serialize(Match, RiotJson.Options);

        }// A game as Riot would send it.

    }

}
