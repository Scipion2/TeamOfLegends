// Tests of the opponents and of the ranks: what is stored for the other side of a game and for the team members.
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
using LolTeam.Contracts.Riot;
using LolTeam.Core.Games;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class OpponentCollectionTests : IDisposable
    {

        // The test game was created on 2 January 2027.
        private static readonly DateTimeOffset RecentNow=new DateTimeOffset(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);

        private readonly TemporaryFolder Folder=new TemporaryFolder();
        private readonly FakeServerClient Server=new FakeServerClient();
        private readonly FakeSettingsStore Settings=new FakeSettingsStore();
        private readonly ManualTimeProvider Time=new ManualTimeProvider(RecentNow);
        private readonly CancellationToken CancelToken=TestContext.Current.CancellationToken;
        private readonly CollectionService Service;

        public OpponentCollectionTests()
        {

            Settings.Current=new AppSettings { DatabasePath=Folder.GetFile("data.db"), CollectedQueueKinds=new List<QueueKind> { QueueKind.Flex, QueueKind.SoloQueue } };
            Server.SignedIn=true;
            Server.Team=MatchData.GetTeam(true);
            Service=new CollectionService(Settings, Server, QueueCatalog.GetEmbedded(), Time, (Delay, Token)=>Task.CompletedTask);

        }// A team that collects Flex and solo queue; the clock is three days after the test game.

        public void Dispose()
        {

            Folder.Dispose();

        }// Deletes the temporary folder.

        private void SetGame(string MatchId, int QueueId)
        {

            Server.Identifiers["p1|"+QueueId]=new List<string> { MatchId };
            Server.MatchJson[MatchId]=MatchData.GetMatchJson(MatchId, QueueId);

        }// Makes a game of the whole team available to player 1.

        private SqliteMatchRepository GetRepository()
        {

            return new SqliteMatchRepository(new SqliteDatabase(Settings.Current.DatabasePath));

        }// The database the service writes to.

        [Fact]
        public async Task ARecentTeamGameKeepsTheChampionPositionAndRankOfEachOpponent()
        {

            SetGame("EUW1_1", 440);
            Server.Ranks["o2"]=new SoloRankResponse(RankTier.Gold, 2, 55);

            await Service.RunAsync(CancelToken);
            IReadOnlyList<StoredOpponent> Opponents=await GetRepository().GetOpponentsAsync("EUW1_1", CancelToken);

            Assert.Equal(5, Opponents.Count);
            Assert.Equal("Enemy0", Opponents[0].ChampionName);
            Assert.Equal(GamePosition.Top, Opponents[0].Position);
            Assert.Equal(RankTier.Unranked, Opponents[0].Rank!.Tier);
            Assert.Equal(RankTier.Gold, Opponents[2].Rank!.Tier);
            Assert.Equal(2, Opponents[2].Rank!.Division);
            Assert.Equal(55, Opponents[2].Rank!.LeaguePoints);
            Assert.Equal(RecentNow, Opponents[2].Rank!.ReadAt);

        }// The rank carries the moment it was read.

        [Fact]
        public async Task OnlyTheFiveOpponentsAreAskedAboutNotTheTeam()
        {

            SetGame("EUW1_1", 440);

            await Service.RunAsync(CancelToken);

            Assert.Contains("o0", Server.RankCalls);
            Assert.Contains("o4", Server.RankCalls);
            Assert.Equal(5, Server.RankCalls.FindAll(Puuid=>Puuid.StartsWith('o')).Count);

        }// Team members are asked about too, but separately (their own rank), never once per game.

        [Fact]
        public async Task AnOldGameKeepsTheChampionsButNoRank()
        {

            Time.SetAdvanced(TimeSpan.FromDays(16));
            SetGame("EUW1_1", 440);

            await Service.RunAsync(CancelToken);
            IReadOnlyList<StoredOpponent> Opponents=await GetRepository().GetOpponentsAsync("EUW1_1", CancelToken);

            Assert.Equal(5, Opponents.Count);
            Assert.All(Opponents, Opponent=>Assert.Null(Opponent.Rank));
            Assert.DoesNotContain(Server.RankCalls, Puuid=>Puuid.StartsWith('o'));

        }// Eighteen days old: a rank read now would not describe the game.

        [Fact]
        public async Task ASoloQueueGameHasNoOpponents()
        {

            SetGame("EUW1_1", 420);

            await Service.RunAsync(CancelToken);

            Assert.Empty(await GetRepository().GetOpponentsAsync("EUW1_1", CancelToken));

        }// Solo queue has no team side: there is nothing to compare.

        [Fact]
        public async Task ARefusalThatWillNotChangeLeavesThatRankUnknown()
        {

            SetGame("EUW1_1", 440);
            Server.RankFailures["o1"]=new ApiException("not found", HttpStatusCode.NotFound, null, null, false);

            CollectionStatus Result=await Service.RunAsync(CancelToken);
            IReadOnlyList<StoredOpponent> Opponents=await GetRepository().GetOpponentsAsync("EUW1_1", CancelToken);

            Assert.Equal(CollectionState.Completed, Result.State);
            Assert.Null(Opponents[1].Rank);
            Assert.NotNull(Opponents[0].Rank);

        }// The other four ranks are kept.

        [Fact]
        public async Task ATemporaryProblemStopsTheGameFromBeingStoredSoItIsTriedAgain()
        {

            SetGame("EUW1_1", 440);
            Server.RankFailures["o1"]=new ApiException("busy", HttpStatusCode.TooManyRequests, null, null, true);

            CollectionStatus Result=await Service.RunAsync(CancelToken);

            Assert.Equal(CollectionState.Failed, Result.State);
            Assert.False(await GetRepository().IsMatchStoredAsync("EUW1_1", CancelToken));

            Server.RankFailures.Clear();

            CollectionStatus Second=await Service.RunAsync(CancelToken);

            Assert.Equal(CollectionState.Completed, Second.State);
            Assert.NotNull((await GetRepository().GetOpponentsAsync("EUW1_1", CancelToken))[1].Rank);

        }// Storing the game without its rank would lose the rank for good.

        [Fact]
        public async Task MemberRanksAreReadOnceForThePlayingMembersOnly()
        {

            Server.Ranks["p1"]=new SoloRankResponse(RankTier.Diamond, 4, 10);

            await Service.RunAsync(CancelToken);

            Assert.Equal(new List<string> { "p1", "p2", "p3", "p4", "p5", "s1" }, Server.RankCalls);

            SqliteMemberRankRepository Ranks=new SqliteMemberRankRepository(new SqliteDatabase(Settings.Current.DatabasePath));
            StoredRank? First=await Ranks.GetRankAsync("p1", CancelToken);

            Assert.Equal(RankTier.Diamond, First!.Tier);
            Assert.Null(await Ranks.GetRankAsync("c1", CancelToken));

            Server.RankCalls.Clear();
            await Service.RunAsync(CancelToken);

            Assert.Empty(Server.RankCalls);

        }// Players and the substitute, not the coach; never read again by a later run.

        [Fact]
        public async Task ARefreshReplacesTheStoredRankAndAFailureKeepsTheOldOne()
        {

            SqliteDatabase Database=new SqliteDatabase(Settings.Current.DatabasePath);

            Database.SetMigrated();

            SqliteMemberRankRepository Ranks=new SqliteMemberRankRepository(Database);
            MemberRankService RankService=new MemberRankService(Server, Ranks, Time);

            Server.Ranks["p1"]=new SoloRankResponse(RankTier.Silver, 1, 0);
            Assert.True(await RankService.SetRankRefreshedAsync("p1", PlatformRoute.Euw1, CancelToken));

            Server.Ranks["p1"]=new SoloRankResponse(RankTier.Gold, 4, 12);
            Assert.True(await RankService.SetRankRefreshedAsync("p1", PlatformRoute.Euw1, CancelToken));
            Assert.Equal(RankTier.Gold, (await Ranks.GetRankAsync("p1", CancelToken))!.Tier);

            Server.RankFailures["p1"]=new ApiException("down", HttpStatusCode.BadGateway, null, null, true);
            Assert.False(await RankService.SetRankRefreshedAsync("p1", PlatformRoute.Euw1, CancelToken));
            Assert.Equal(RankTier.Gold, (await Ranks.GetRankAsync("p1", CancelToken))!.Tier);

        }// The player's own request: a new rank replaces the old, an error changes nothing.

    }

}
