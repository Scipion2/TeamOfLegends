// Tests of the reading of Riot match-v5 payloads.
using System;
using System.IO;
using System.Text.Json;
using LolTeam.Contracts.Json;
using LolTeam.Contracts.Riot;
using Xunit;

namespace LolTeam.Contracts.Tests
{

    public sealed class RiotJsonTests
    {

        private static MatchDto GetSample()
        {

            return RiotJson.GetMatch(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", "match.json")));

        }// Reads the sample game copied next to the tests.

        [Fact]
        public void RiotFieldNamesAreRecognized()
        {

            MatchDto Match=GetSample();

            Assert.Equal("EUW1_7000000001", Match.Metadata.MatchId);
            Assert.Equal(2, Match.Metadata.Participants.Count);
            Assert.Equal(420, Match.Info.QueueId);
            Assert.Equal(1834, Match.Info.GameDuration);
            Assert.Equal(1798801900000L, Match.Info.GameEndTimestamp);
            Assert.Equal("EUW1", Match.Info.PlatformId);
            Assert.Equal(2, Match.Info.Participants.Count);

        }// camelCase in the JSON, PascalCase in the code.

        [Fact]
        public void ParticipantFieldsAreFilled()
        {

            ParticipantDto First=GetSample().Info.Participants[0];

            Assert.Equal("puuid-a", First.Puuid);
            Assert.Equal("Jean Michel", First.RiotIdGameName);
            Assert.Equal("MIDDLE", First.TeamPosition);
            Assert.Equal(100, First.TeamId);
            Assert.True(First.Win);
            Assert.Equal(8, First.Kills);
            Assert.Equal(27500, First.TotalDamageDealtToChampions);
            Assert.Equal(6655, First.Item0);
            Assert.Equal(3340, First.Item6);
            Assert.True(First.FirstBloodKill);

        }// Every listed statistic is read.

        [Fact]
        public void UnknownFieldsAreIgnoredAndMissingFieldsTakeDefaults()
        {

            ParticipantDto Second=GetSample().Info.Participants[1];

            Assert.Equal("LeeSin", Second.ChampionName);
            Assert.Equal(string.Empty, Second.RiotIdGameName);
            Assert.Equal(0, Second.VisionScore);
            Assert.False(Second.GameEndedInEarlySurrender);

        }// Riot adds fields all the time, and older games lack some.

        [Fact]
        public void TeamsAndBansAreRead()
        {

            MatchDto Match=GetSample();

            Assert.Equal(2, Match.Info.Teams.Count);
            Assert.Equal(157, Match.Info.Teams[0].Bans[0].ChampionId);
            Assert.Empty(Match.Info.Teams[1].Bans);

        }// Bans of each side.

        [Theory]
        [InlineData("null")]
        [InlineData("not json")]
        public void InvalidPayloadThrowsJsonException(string Json)
        {

            Assert.ThrowsAny<JsonException>(()=>RiotJson.GetMatch(Json));

        }// Callers catch one exception type.

    }

}
