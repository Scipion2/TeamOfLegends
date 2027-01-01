// Tests of the queue catalog (embedded file and custom files).
using System;
using System.Collections.Generic;
using System.Text.Json;
using LolTeam.Contracts.Enums;
using LolTeam.Core.Games;
using Xunit;

namespace LolTeam.Core.Tests
{

    public sealed class QueueCatalogTests
    {

        [Theory]
        [InlineData(420, QueueKind.SoloQueue)]
        [InlineData(440, QueueKind.Flex)]
        [InlineData(700, QueueKind.Clash)]
        [InlineData(400, QueueKind.Other)]
        [InlineData(99999, QueueKind.Other)]
        public void EmbeddedCatalogKnowsTheMainQueues(int QueueId, QueueKind Expected)
        {

            Assert.Equal(Expected, QueueCatalog.GetEmbedded().GetKind(QueueId));

        }// An unknown queue is Other, never an error.

        [Fact]
        public void TournamentQueueCanBeAddedByEditingTheFileOnly()
        {

            QueueCatalog Catalog=QueueCatalog.GetFromJson("{ \"queues\": [ { \"queueId\": 1234, \"kind\": \"Tournament\", \"description\": \"Ranked 5s\" } ] }");

            Assert.Equal(QueueKind.Tournament, Catalog.GetKind(1234));
            Assert.Equal("Ranked 5s", Catalog.GetDefinition(1234)!.Description);
            Assert.Null(Catalog.GetDefinition(420));

        }// No code change when Riot gives the identifier.

        [Fact]
        public void LaterDefinitionReplacesAnEarlierOne()
        {

            QueueCatalog Catalog=new QueueCatalog(new List<QueueDefinition>
            {

                new QueueDefinition(1, QueueKind.Flex, "first"),
                new QueueDefinition(1, QueueKind.Clash, "second"),

            });

            Assert.Equal(QueueKind.Clash, Catalog.GetKind(1));

        }// Last one wins.

        [Theory]
        [InlineData("null")]
        [InlineData("{ \"queues\": [ { \"queueId\": 1, \"kind\": \"NotAKind\" } ] }")]
        public void BrokenFileThrowsJsonException(string Json)
        {

            Assert.ThrowsAny<JsonException>(()=>QueueCatalog.GetFromJson(Json));

        }// A bad file must be noticed, not ignored.

        [Fact]
        public void QueueIdsOfAKindAreListedInOrder()
        {

            QueueCatalog Catalog=new QueueCatalog(new List<QueueDefinition>
            {

                new QueueDefinition(700, QueueKind.Clash, "clash"),
                new QueueDefinition(440, QueueKind.Flex, "flex"),
                new QueueDefinition(1300, QueueKind.Flex, "other flex"),
                new QueueDefinition(420, QueueKind.SoloQueue, "solo"),

            });

            Assert.Equal(new List<int> { 440, 1300 }, Catalog.GetQueueIds(QueueKind.Flex));
            Assert.Empty(Catalog.GetQueueIds(QueueKind.Tournament));
            Assert.Equal(new List<int> { 420 }, QueueCatalog.GetEmbedded().GetQueueIds(QueueKind.SoloQueue));

        }// Used to ask the server for the games of the queues to collect.

    }

}
