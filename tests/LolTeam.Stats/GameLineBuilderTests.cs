// Tests of the construction of lines from a game.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Core.Games;
using LolTeam.Stats.Model;
using Xunit;

namespace LolTeam.Stats.Tests
{

    public sealed class GameLineBuilderTests
    {

        private static ParticipantDto GetParticipant(string Puuid, int TeamId, string Position, int Kills)
        {

            return new ParticipantDto
            {

                Puuid=Puuid,
                TeamId=TeamId,
                TeamPosition=Position,
                ChampionId=Kills+100,
                ChampionName="Champion"+Kills,
                Win=TeamId==100,
                Kills=Kills,
                Deaths=1,
                Assists=2,
                TotalMinionsKilled=150,
                NeutralMinionsKilled=10,
                GoldEarned=10000,
                TotalDamageDealtToChampions=20000,
                VisionScore=15,

            };

        }// A participant with a few statistics.

        private static MatchDto GetMatch()
        {

            List<ParticipantDto> Participants=new List<ParticipantDto>
            {

                GetParticipant("p1", 100, "TOP", 1),
                GetParticipant("p2", 100, "JUNGLE", 2),
                GetParticipant("p3", 100, "MIDDLE", 3),
                GetParticipant("p4", 100, "BOTTOM", 4),
                GetParticipant("s1", 100, "UTILITY", 5),
                GetParticipant("o1", 200, "TOP", 9),
                GetParticipant("o2", 200, "JUNGLE", 9),
                GetParticipant("o3", 200, "MIDDLE", 9),
                GetParticipant("o4", 200, "BOTTOM", 9),
                GetParticipant("o5", 200, "UTILITY", 9),

            };

            return new MatchDto
            {

                Metadata=new MatchMetadataDto { MatchId="EUW1_1" },
                Info=new MatchInfoDto { GameCreation=1798761600000, GameDuration=1800, QueueId=420, Participants=Participants },

            };

        }// Blue side is the team (four starters and a substitute), red side is the opponent.

        [Fact]
        public void OneLinePerTeamPlayerAndNoneForOpponents()
        {

            GameLineBuilder Builder=new GameLineBuilder(QueueCatalog.GetEmbedded());
            TeamParticipation Participation=new TeamParticipation(TeamSide.Blue, new List<string> { "p1", "p2", "p3", "p4" }, new List<string> { "s1" });

            IReadOnlyList<PlayerGameLine> Lines=Builder.GetLines(GetMatch(), Participation, 7);

            Assert.Equal(5, Lines.Count);
            Assert.DoesNotContain(Lines, Line=>Line.Puuid.StartsWith('o'));

        }// Five lines.

        [Fact]
        public void LineHoldsGameFieldsAndTeamTotals()
        {

            GameLineBuilder Builder=new GameLineBuilder(QueueCatalog.GetEmbedded());
            TeamParticipation Participation=new TeamParticipation(TeamSide.Blue, new List<string> { "p1", "p2", "p3", "p4" }, new List<string> { "s1" });

            PlayerGameLine Mid=Builder.GetLines(GetMatch(), Participation, 7)[2];

            Assert.Equal(7, Mid.LinesVersion);
            Assert.Equal("EUW1_1", Mid.MatchId);
            Assert.Equal(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), Mid.GameStart);
            Assert.Equal(QueueKind.SoloQueue, Mid.QueueKind);
            Assert.Equal(GamePosition.Middle, Mid.Position);
            Assert.Equal(TeamSide.Blue, Mid.Side);
            Assert.True(Mid.Win);
            Assert.False(Mid.IsRemake);
            Assert.Equal("Champion3", Mid.ChampionName);
            Assert.Equal(160, Mid.CreepScore);
            Assert.Equal(1800, Mid.DurationSeconds);
            Assert.Equal(15, Mid.TeamKills);
            Assert.Equal(50000, Mid.TeamGold);
            Assert.Equal(100000, Mid.TeamDamage);

        }// Creep score is lane plus jungle, team kills 1 + 2 + 3 + 4 + 5.

        [Fact]
        public void SubstituteIsMarked()
        {

            GameLineBuilder Builder=new GameLineBuilder(QueueCatalog.GetEmbedded());
            TeamParticipation Participation=new TeamParticipation(TeamSide.Blue, new List<string> { "p1", "p2", "p3", "p4" }, new List<string> { "s1" });

            IReadOnlyList<PlayerGameLine> Lines=Builder.GetLines(GetMatch(), Participation, 1);

            Assert.True(Lines[4].IsSubstitute);
            Assert.False(Lines[0].IsSubstitute);

        }// Only s1 is a substitute.

        [Fact]
        public void ShortGameIsMarkedAsRemake()
        {

            MatchDto Match=GetMatch() with { Info=GetMatch().Info with { GameDuration=240 } };
            GameLineBuilder Builder=new GameLineBuilder(QueueCatalog.GetEmbedded());
            TeamParticipation Participation=new TeamParticipation(TeamSide.Blue, new List<string> { "p1", "p2", "p3", "p4" }, new List<string> { "s1" });

            Assert.True(Builder.GetLines(Match, Participation, 1)[0].IsRemake);

        }// Four minutes.

    }

}
