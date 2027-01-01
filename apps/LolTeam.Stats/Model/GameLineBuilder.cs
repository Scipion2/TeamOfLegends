// Builds the lines of a game: one per player of the team.
using System;
using System.Collections.Generic;
using System.Linq;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Core.Games;
using LolTeam.Core.Riot;

namespace LolTeam.Stats.Model
{

    public sealed class GameLineBuilder
    {

        private readonly QueueCatalog Queues;
        private readonly GameEligibilityRules Eligibility;

        public GameLineBuilder(QueueCatalog Queues, GameEligibilityRules? Eligibility=null)
        {

            this.Queues=Queues;
            this.Eligibility=Eligibility??new GameEligibilityRules();

        }// Stores the collaborators.

        public IReadOnlyList<PlayerGameLine> GetLines(MatchDto Match, TeamParticipation Participation, int LinesVersion)
        {

            int TeamKills=0;
            int TeamGold=0;
            int TeamDamage=0;

            for(int Index=0; Index<Match.Info.Participants.Count; Index++)
            {

                ParticipantDto Participant=Match.Info.Participants[Index];

                if(Participant.TeamId!=(int)Participation.Side)
                    continue;

                TeamKills+=Participant.Kills;
                TeamGold+=Participant.GoldEarned;
                TeamDamage+=Participant.TotalDamageDealtToChampions;

            }

            DateTimeOffset GameStart=DateTimeOffset.FromUnixTimeMilliseconds(Match.Info.GameCreation);
            QueueKind Kind=Queues.GetKind(Match.Info.QueueId);
            bool IsRemake=Eligibility.IsRemake(Match);
            List<PlayerGameLine> Lines=new List<PlayerGameLine>();

            for(int Index=0; Index<Match.Info.Participants.Count; Index++)
            {

                ParticipantDto Participant=Match.Info.Participants[Index];
                bool IsStarter=Participation.StarterPuuids.Contains(Participant.Puuid);
                bool IsSubstitute=Participation.SubstitutePuuids.Contains(Participant.Puuid);

                if(Participant.TeamId!=(int)Participation.Side || (!IsStarter && !IsSubstitute))
                    continue;

                Lines.Add(new PlayerGameLine
                {

                    LinesVersion=LinesVersion,
                    MatchId=Match.Metadata.MatchId,
                    GameStart=GameStart,
                    QueueKind=Kind,
                    IsRemake=IsRemake,
                    Puuid=Participant.Puuid,
                    Position=PositionMapping.GetPosition(Participant.TeamPosition),
                    ChampionId=Participant.ChampionId,
                    ChampionName=Participant.ChampionName,
                    Win=Participant.Win,
                    Side=Participation.Side,
                    IsSubstitute=IsSubstitute,
                    DurationSeconds=Match.Info.GameDuration,
                    Kills=Participant.Kills,
                    Deaths=Participant.Deaths,
                    Assists=Participant.Assists,
                    CreepScore=Participant.TotalMinionsKilled+Participant.NeutralMinionsKilled,
                    Gold=Participant.GoldEarned,
                    DamageToChampions=Participant.TotalDamageDealtToChampions,
                    VisionScore=Participant.VisionScore,
                    TeamKills=TeamKills,
                    TeamGold=TeamGold,
                    TeamDamage=TeamDamage,

                });

            }

            return Lines;

        }// Lines of the five players of the team; opponents are ignored.

    }

}
