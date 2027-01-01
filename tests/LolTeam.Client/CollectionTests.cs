// Tests of the whole collection: fake server in, real SQLite database out.
using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Errors;
using LolTeam.Client.LocalData;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Collection;
using LolTeam.Client.Tests.Support;
using LolTeam.Contracts.Enums;
using LolTeam.Core.Games;
using LolTeam.Stats.Model;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class CollectionTests : IDisposable
    {

        private readonly TemporaryFolder Folder=new TemporaryFolder();
        private readonly FakeServerClient Server=new FakeServerClient();
        private readonly FakeSettingsStore Settings=new FakeSettingsStore();
        private readonly ManualTimeProvider Time=new ManualTimeProvider(new DateTimeOffset(2027, 2, 1, 12, 0, 0, TimeSpan.Zero));
        private readonly CancellationToken CancelToken=TestContext.Current.CancellationToken;
        private readonly CollectionService Service;

        public CollectionTests()
        {

            Settings.Current=new AppSettings { DatabasePath=Folder.GetFile("data.db"), CollectedQueueKinds=new List<QueueKind> { QueueKind.Flex } };
            Server.SignedIn=true;
            Server.Team=MatchData.GetTeam();
            Service=new CollectionService(Settings, Server, QueueCatalog.GetEmbedded(), Time, (Delay, Token)=>Task.CompletedTask);

        }// A signed-in user with a team, collecting Flex into a temporary database.

        public void Dispose()
        {

            Folder.Dispose();

        }// Deletes the temporary folder.

        private void SetFlexGame(string MatchId, string Puuid="p1")
        {

            Server.Identifiers[Puuid+"|440"]=new List<string>(Server.Identifiers.TryGetValue(Puuid+"|440", out List<string>? Existing) ? Existing : new List<string>()) { MatchId };
            Server.MatchJson[MatchId]=MatchData.GetMatchJson(MatchId, 440);

        }// Makes a Flex game of the whole team available.

        private SqliteMatchRepository GetRepository()
        {

            return new SqliteMatchRepository(new SqliteDatabase(Settings.Current.DatabasePath));

        }// The database the service writes to.

        [Fact]
        public async Task NotSignedInDoesNothing()
        {

            Server.SignedIn=false;

            CollectionStatus Result=await Service.RunAsync(CancelToken);

            Assert.Equal(CollectionState.NotSignedIn, Result.State);
            Assert.Empty(Server.Queries);

        }// No request without a sign-in.

        [Fact]
        public async Task NoTeamIsReported()
        {

            Server.Team=null;

            Assert.Equal(CollectionState.NoTeam, (await Service.RunAsync(CancelToken)).State);

        }// The screen tells the user to create a team.

        [Fact]
        public async Task GamesAreDownloadedStoredWithTheirLinesAndCounted()
        {

            SetFlexGame("EUW1_1");
            SetFlexGame("EUW1_2");

            CollectionStatus Result=await Service.RunAsync(CancelToken);
            IReadOnlyList<PlayerGameLine> Lines=await GetRepository().GetLinesAsync(null, null, CancelToken);

            Assert.Equal(CollectionState.Completed, Result.State);
            Assert.Equal(2, Result.NewMatches);
            Assert.Equal(10, Lines.Count);
            Assert.Equal(QueueKind.Flex, Lines[0].QueueKind);
            Assert.StartsWith("Champ", Lines[0].ChampionName, StringComparison.Ordinal);
            Assert.Equal(CollectionService.CurrentLinesVersion, Lines[0].LinesVersion);
            Assert.Equal(2, (await GetRepository().GetOutdatedMatchIdsAsync(99, CancelToken)).Count);

        }// Five players in two games.

        [Fact]
        public async Task SameGameFoundByEveryMemberIsDownloadedOnce()
        {

            for(int Index=1; Index<=5; Index++)
                SetFlexGame("EUW1_1", "p"+Index);

            await Service.RunAsync(CancelToken);

            Assert.Equal(new List<string> { "EUW1_1" }, Server.Downloads);

        }// Merged without duplicates.

        [Fact]
        public async Task SecondRunDownloadsNothingAndAddsNothing()
        {

            SetFlexGame("EUW1_1");

            await Service.RunAsync(CancelToken);
            Server.Downloads.Clear();

            CollectionStatus Second=await Service.RunAsync(CancelToken);

            Assert.Equal(CollectionState.Completed, Second.State);
            Assert.Equal(0, Second.NewMatches);
            Assert.Empty(Server.Downloads);
            Assert.Equal(5, (await GetRepository().GetLinesAsync(null, null, CancelToken)).Count);

        }// Idempotent.

        [Fact]
        public async Task FirstRunLooksBackOneYearThenOnlyRecentDays()
        {

            SetFlexGame("EUW1_1");

            await Service.RunAsync(CancelToken);

            MatchIdsFirst();

            Time.SetAdvanced(TimeSpan.FromDays(10));
            Server.Queries.Clear();

            await Service.RunAsync(CancelToken);

            Assert.All(Server.Queries, Query=>Assert.Equal(new DateTimeOffset(2027, 2, 1, 12, 0, 0, TimeSpan.Zero).AddDays(-1), Query.StartTime));

        }// After a success the window starts one day before that success.

        private void MatchIdsFirst()
        {

            Assert.All(Server.Queries, Query=>Assert.Equal(MatchData.TeamCreatedAt.AddYears(-1), Query.StartTime));

        }// The first run started one year before the team was created.

        [Fact]
        public async Task LastSuccessIsStoredAndReadBack()
        {

            SetFlexGame("EUW1_1");

            Assert.Null(await Service.GetLastSuccessAsync(CancelToken));

            await Service.RunAsync(CancelToken);

            Assert.Equal(new DateTimeOffset(2027, 2, 1, 12, 0, 0, TimeSpan.Zero), await Service.GetLastSuccessAsync(CancelToken));

        }// It survives a restart because it lives in the database.

        [Fact]
        public async Task OnlyCollectedQueuesAreAskedFor()
        {

            Settings.Current=Settings.Current with { CollectedQueueKinds=new List<QueueKind> { QueueKind.Flex, QueueKind.Clash } };

            await Service.RunAsync(CancelToken);

            HashSet<int?> Asked=new HashSet<int?>();

            for(int Index=0; Index<Server.Queries.Count; Index++)
                Asked.Add(Server.Queries[Index].QueueId);

            Assert.Contains(440, Asked);
            Assert.Contains(700, Asked);
            Assert.DoesNotContain(420, Asked);

        }// Solo queue and the rest are not requested.

        [Fact]
        public async Task CoachesAndUnplacedMembersAreNotListed()
        {

            await Service.RunAsync(CancelToken);

            HashSet<string> Asked=new HashSet<string>();

            for(int Index=0; Index<Server.Queries.Count; Index++)
                Asked.Add(Server.Queries[Index].Puuid);

            Assert.Contains("s1", Asked);
            Assert.DoesNotContain("c1", Asked);
            Assert.Equal(6, Asked.Count);

        }// Five players and the substitute.

        [Fact]
        public async Task SoloQueueIsAskedOnlyForPlayersWhoOptedIn()
        {

            Settings.Current=Settings.Current with { CollectedQueueKinds=new List<QueueKind> { QueueKind.SoloQueue } };
            Server.Team=MatchData.GetTeam(SoloQueueOptInForP1:true);

            await Service.RunAsync(CancelToken);

            Assert.Single(Server.Queries);
            Assert.Equal("p1", Server.Queries[0].Puuid);
            Assert.Equal(420, Server.Queries[0].QueueId);

        }// Opt-in is per player.

        [Fact]
        public async Task SoloQueueGameGivesLinesOnlyForThePlayerWhoOptedIn()
        {

            Settings.Current=Settings.Current with { CollectedQueueKinds=new List<QueueKind> { QueueKind.SoloQueue } };
            Server.Team=MatchData.GetTeam(SoloQueueOptInForP1:true);
            Server.Identifiers["p1|420"]=new List<string> { "EUW1_9" };
            Server.MatchJson["EUW1_9"]=MatchData.GetMatchJson("EUW1_9", 420, new string[] { "p1", "r1", "r2", "r3", "r4" });

            await Service.RunAsync(CancelToken);

            IReadOnlyList<PlayerGameLine> Lines=await GetRepository().GetLinesAsync(null, null, CancelToken);

            Assert.Single(Lines);
            Assert.Equal("p1", Lines[0].Puuid);
            Assert.Equal(QueueKind.SoloQueue, Lines[0].QueueKind);

        }// A solo game does not need the five team players.

        [Fact]
        public async Task TeamGameWithAStrangerInItGivesNoLineButIsStored()
        {

            Server.Identifiers["p1|440"]=new List<string> { "EUW1_5" };
            Server.MatchJson["EUW1_5"]=MatchData.GetMatchJson("EUW1_5", 440, new string[] { "p1", "p2", "p3", "p4", "stranger" });

            CollectionStatus Result=await Service.RunAsync(CancelToken);

            Assert.Equal(1, Result.NewMatches);
            Assert.Empty(await GetRepository().GetLinesAsync(null, null, CancelToken));
            Assert.True(await GetRepository().IsMatchStoredAsync("EUW1_5", CancelToken));

        }// Four members and a stranger is not a team game, but the game is remembered.

        [Fact]
        public async Task ManyGamesArePagedByHundreds()
        {

            List<string> Many=new List<string>();

            for(int Index=0; Index<250; Index++)
            {

                Many.Add("EUW1_"+Index);
                Server.MatchJson["EUW1_"+Index]=MatchData.GetMatchJson("EUW1_"+Index, 440);

            }

            Server.Identifiers["p1|440"]=Many;

            CollectionStatus Result=await Service.RunAsync(CancelToken);

            Assert.Equal(250, Result.NewMatches);

            List<int> Starts=new List<int>();

            for(int Index=0; Index<Server.Queries.Count; Index++)
            {

                if(Server.Queries[Index].Puuid=="p1" && Server.Queries[Index].QueueId==440)
                    Starts.Add(Server.Queries[Index].StartIndex);

            }

            Assert.Equal(new List<int> { 0, 100, 200 }, Starts);

        }// Three pages: 100, 100 and 50.

        [Fact]
        public async Task UnreadableGameIsSkippedAndTheRunDoesNotCountAsSuccess()
        {

            SetFlexGame("EUW1_1");
            Server.Identifiers["p1|440"].Add("EUW1_BAD");
            Server.MatchJson["EUW1_BAD"]="not json";

            CollectionStatus Result=await Service.RunAsync(CancelToken);

            Assert.Equal(CollectionState.Completed, Result.State);
            Assert.Equal(1, Result.NewMatches);
            Assert.Equal("EUW1_BAD", Result.Detail);
            Assert.Null(await Service.GetLastSuccessAsync(CancelToken));

        }// The good game is kept; the bad one is retried next time.

        [Fact]
        public async Task ServerErrorBecomesAFailedStatusWithItsMessage()
        {

            Server.IdsFailure=new ApiException("Bad", HttpStatusCode.BadRequest, "{\"code\":\"validationFailed\",\"message\":\"Invalid platform\"}", null, false);

            CollectionStatus Result=await Service.RunAsync(CancelToken);

            Assert.Equal(CollectionState.Failed, Result.State);
            Assert.Equal("Invalid platform", Result.Detail);
            Assert.Null(await Service.GetLastSuccessAsync(CancelToken));

        }// A 4xx is not retried and the message reaches the user.

        [Fact]
        public async Task TemporaryServerErrorIsRetriedThenReported()
        {

            SetFlexGame("EUW1_1");
            Server.MatchFailure=new ApiException("down", HttpStatusCode.ServiceUnavailable, null, null, true);

            CollectionStatus Result=await Service.RunAsync(CancelToken);

            Assert.Equal(CollectionState.Failed, Result.State);
            Assert.True(Server.Downloads.Count>1);

        }// A 503 is tried several times before giving up.

        [Fact]
        public async Task BrokenDatabasePathIsReportedNotThrown()
        {

            System.IO.File.WriteAllText(Folder.GetFile("blocker"), "x");
            Settings.Current=Settings.Current with { DatabasePath=Folder.GetFile("blocker/data.db") };

            CollectionStatus Result=await Service.RunAsync(CancelToken);

            Assert.Equal(CollectionState.Failed, Result.State);
            Assert.False(string.IsNullOrEmpty(Result.Detail));

        }// A file where a folder should be.

        [Fact]
        public async Task CancellationIsReportedAsCancelled()
        {

            SetFlexGame("EUW1_1");

            using CancellationTokenSource Source=new CancellationTokenSource();

            Source.Cancel();

            Assert.Equal(CollectionState.Cancelled, (await Service.RunAsync(Source.Token)).State);

        }// Not a failure.

        [Fact]
        public async Task SecondRunAtTheSameTimeReturnsAtOnce()
        {

            TaskCompletionSource Gate=new TaskCompletionSource();

            Server.Team=MatchData.GetTeam();
            SetFlexGame("EUW1_1");

            BlockingServer Blocking=new BlockingServer(Server, Gate.Task);
            CollectionService Slow=new CollectionService(Settings, Blocking, QueueCatalog.GetEmbedded(), Time);

            Task<CollectionStatus> First=Slow.RunAsync(CancelToken);

            await Blocking.Entered.Task;

            CollectionStatus Second=await Slow.RunAsync(CancelToken);

            Assert.Equal(CollectionState.Running, Second.State);

            Gate.SetResult();

            Assert.Equal(CollectionState.Completed, (await First).State);

        }// A manual refresh during a run changes nothing.

        [Fact]
        public async Task StatusChangesAreAnnounced()
        {

            SetFlexGame("EUW1_1");

            List<CollectionState> States=new List<CollectionState>();

            Service.StatusChanged+=(Sender, Arguments)=>
            {

                lock(States)
                    States.Add(Service.Status.State);

            };

            await Service.RunAsync(CancelToken);

            Assert.Equal(CollectionState.Running, States[0]);
            Assert.Equal(CollectionState.Completed, States[States.Count-1]);

        }// Starts with Running, ends with Completed.

        [Fact]
        public async Task GamesStoredWithAnOlderLineFormatAreRebuiltFromTheirRawJson()
        {

            SqliteDatabase Database=new SqliteDatabase(Settings.Current.DatabasePath);

            Database.SetMigrated();

            SqliteMatchRepository Repository=new SqliteMatchRepository(Database);
            string Json=MatchData.GetMatchJson("EUW1_7", 440);

            await Repository.SetMatchStoredAsync(new StoredMatch("EUW1_7", "EUW1", DateTimeOffset.FromUnixTimeMilliseconds(1798848000000), 440, 1800, 0, Json), new List<PlayerGameLine>(), CancelToken);

            await Service.RunAsync(CancelToken);

            Assert.Empty(await Repository.GetOutdatedMatchIdsAsync(CollectionService.CurrentLinesVersion, CancelToken));
            Assert.Equal(5, (await Repository.GetLinesAsync(null, null, CancelToken)).Count);

        }// Version 0 lines were empty: after the run the game has its five lines.

    }

}
