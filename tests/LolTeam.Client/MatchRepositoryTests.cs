// Tests of the storage of games and lines, on a temporary database.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Client.LocalData;
using LolTeam.Client.Tests.Support;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Model;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class MatchRepositoryTests : IDisposable
    {

        private static readonly DateTimeOffset Start=new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

        private readonly TemporaryFolder Folder=new TemporaryFolder();
        private readonly SqliteDatabase Database;
        private readonly SqliteMatchRepository Repository;
        private readonly CancellationToken CancelToken=TestContext.Current.CancellationToken;

        public MatchRepositoryTests()
        {

            Database=new SqliteDatabase(Folder.GetFile("data.db"));
            Database.SetMigrated();
            Repository=new SqliteMatchRepository(Database);

        }// A migrated database.

        public void Dispose()
        {

            Folder.Dispose();

        }// Deletes the temporary folder.

        private static StoredMatch GetMatch(string Id, DateTimeOffset GameStart, int LinesVersion=1)
        {

            return new StoredMatch(Id, "EUW1", GameStart, 420, 1800, LinesVersion, "{\"id\":\""+Id+"\"}");

        }// A stored game.

        private static List<PlayerGameLine> GetLines(string MatchId, DateTimeOffset GameStart, int LinesVersion=1)
        {

            return new List<PlayerGameLine>
            {

                new PlayerGameLine { MatchId=MatchId, Puuid="p1", GameStart=GameStart, QueueKind=QueueKind.SoloQueue, Position=GamePosition.Middle, Win=true, Kills=5, LinesVersion=LinesVersion },
                new PlayerGameLine { MatchId=MatchId, Puuid="p2", GameStart=GameStart, QueueKind=QueueKind.SoloQueue, Position=GamePosition.Top, IsSubstitute=true, Deaths=3, LinesVersion=LinesVersion },

            };

        }// Two lines for a game.

        private int GetCount(string Table)
        {

            using SqliteConnection Connection=Database.GetConnection();
            using SqliteCommand Command=Connection.CreateCommand();

            // The table name comes from the tests, never from a user.
#pragma warning disable CA2100
            Command.CommandText="SELECT COUNT(*) FROM "+Table;
#pragma warning restore CA2100

            return Convert.ToInt32(Command.ExecuteScalar(), CultureInfo.InvariantCulture);

        }// Number of rows in a table.

        [Fact]
        public async Task StoredMatchIsFoundAndUnknownOneIsNot()
        {

            Assert.False(await Repository.IsMatchStoredAsync("M1", CancelToken));

            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), CancelToken);

            Assert.True(await Repository.IsMatchStoredAsync("M1", CancelToken));
            Assert.False(await Repository.IsMatchStoredAsync("M2", CancelToken));

        }// Lookup by identifier.

        [Fact]
        public async Task OpponentsAreStoredWithOrWithoutRankAndReadBackInOrder()
        {

            List<StoredOpponent> Opponents=new List<StoredOpponent>
            {

                new StoredOpponent(1, GamePosition.Jungle, "Lux", null),
                new StoredOpponent(0, GamePosition.Top, "Garen", new StoredRank(RankTier.Master, 0, 120, Start)),

            };

            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), Opponents, CancelToken);

            IReadOnlyList<StoredOpponent> Read=await Repository.GetOpponentsAsync("M1", CancelToken);

            Assert.Equal(2, Read.Count);
            Assert.Equal("Garen", Read[0].ChampionName);
            Assert.Equal(new StoredRank(RankTier.Master, 0, 120, Start), Read[0].Rank);
            Assert.Equal(GamePosition.Jungle, Read[1].Position);
            Assert.Null(Read[1].Rank);

        }// A rank that was not read stays unknown, it is not turned into "unranked".

        [Fact]
        public async Task StoringAGameAgainReplacesItsOpponents()
        {

            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), new List<StoredOpponent> { new StoredOpponent(0, GamePosition.Top, "Garen", null), new StoredOpponent(1, GamePosition.Jungle, "Lux", null) }, CancelToken);
            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), new List<StoredOpponent> { new StoredOpponent(0, GamePosition.Top, "Zed", null) }, CancelToken);

            Assert.Equal(1, GetCount("match_opponents"));
            Assert.Equal("Zed", (await Repository.GetOpponentsAsync("M1", CancelToken))[0].ChampionName);

        }// No leftover opponent from the first version.

        [Fact]
        public async Task StoringAGameAgainWithoutOpponentsRemovesThem()
        {

            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), new List<StoredOpponent> { new StoredOpponent(0, GamePosition.Top, "Garen", null) }, CancelToken);
            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), CancelToken);

            Assert.Empty(await Repository.GetOpponentsAsync("M1", CancelToken));

        }// The short form stores no opponent.

        [Fact]
        public async Task StoringTheSameGameTwiceGivesNoDuplicate()
        {

            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), CancelToken);
            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), CancelToken);

            Assert.Equal(1, GetCount("matches"));
            Assert.Equal(2, GetCount("game_lines"));

        }// Idempotent write.

        [Fact]
        public async Task StoringAGameAgainReplacesItsLines()
        {

            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), CancelToken);
            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), new List<PlayerGameLine> { GetLines("M1", Start)[0] }, CancelToken);

            Assert.Equal(1, GetCount("game_lines"));

        }// No stale line stays behind.

        [Fact]
        public async Task LinesComeBackIntactAndInDateOrder()
        {

            await Repository.SetMatchStoredAsync(GetMatch("M2", Start.AddDays(1)), GetLines("M2", Start.AddDays(1)), CancelToken);
            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), CancelToken);

            IReadOnlyList<PlayerGameLine> Lines=await Repository.GetLinesAsync(null, null, CancelToken);

            Assert.Equal(4, Lines.Count);
            Assert.Equal("M1", Lines[0].MatchId);
            Assert.Equal("M2", Lines[3].MatchId);
            Assert.Equal(QueueKind.SoloQueue, Lines[0].QueueKind);
            Assert.Equal(GamePosition.Middle, Lines[0].Position);
            Assert.True(Lines[0].Win);
            Assert.Equal(5, Lines[0].Kills);
            Assert.True(Lines[1].IsSubstitute);
            Assert.Equal(Start, Lines[0].GameStart);

        }// Enums and dates survive the round trip.

        [Fact]
        public async Task DateRangeIncludesBothBounds()
        {

            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), CancelToken);
            await Repository.SetMatchStoredAsync(GetMatch("M2", Start.AddDays(1)), GetLines("M2", Start.AddDays(1)), CancelToken);
            await Repository.SetMatchStoredAsync(GetMatch("M3", Start.AddDays(2)), GetLines("M3", Start.AddDays(2)), CancelToken);

            IReadOnlyList<PlayerGameLine> Both=await Repository.GetLinesAsync(Start, Start.AddDays(1), CancelToken);
            IReadOnlyList<PlayerGameLine> Outside=await Repository.GetLinesAsync(Start.AddSeconds(1), Start.AddDays(1).AddSeconds(-1), CancelToken);
            IReadOnlyList<PlayerGameLine> OnlyFrom=await Repository.GetLinesAsync(Start.AddDays(2), null, CancelToken);

            Assert.Equal(4, Both.Count);
            Assert.Empty(Outside);
            Assert.Equal(2, OnlyFrom.Count);

        }// Same rule as the statistics filter.

        [Fact]
        public async Task RawJsonIsKeptUnchanged()
        {

            await Repository.SetMatchStoredAsync(GetMatch("M1", Start), GetLines("M1", Start), CancelToken);

            Assert.Equal("{\"id\":\"M1\"}", await Repository.GetRawJsonAsync("M1", CancelToken));
            Assert.Null(await Repository.GetRawJsonAsync("nope", CancelToken));

        }// Needed to rebuild the lines later.

        [Fact]
        public async Task OutdatedGamesAreListedAndCanBeRebuilt()
        {

            await Repository.SetMatchStoredAsync(GetMatch("M1", Start, 1), GetLines("M1", Start, 1), CancelToken);
            await Repository.SetMatchStoredAsync(GetMatch("M2", Start.AddDays(1), 2), GetLines("M2", Start.AddDays(1), 2), CancelToken);

            IReadOnlyList<string> Outdated=await Repository.GetOutdatedMatchIdsAsync(2, CancelToken);

            Assert.Equal(new List<string> { "M1" }, Outdated);

            await Repository.SetLinesReplacedAsync("M1", 2, new List<PlayerGameLine> { GetLines("M1", Start, 2)[0] }, CancelToken);

            Assert.Empty(await Repository.GetOutdatedMatchIdsAsync(2, CancelToken));
            Assert.Equal(3, (await Repository.GetLinesAsync(null, null, CancelToken)).Count);

        }// Rebuilding replaces the old lines and records the new version.

        [Fact]
        public async Task GameWithoutLinesIsStoredAndNotOutdated()
        {

            await Repository.SetMatchStoredAsync(GetMatch("M1", Start, 3), new List<PlayerGameLine>(), CancelToken);

            Assert.True(await Repository.IsMatchStoredAsync("M1", CancelToken));
            Assert.Empty(await Repository.GetOutdatedMatchIdsAsync(3, CancelToken));

        }// A game where none of our players took part is still remembered (it is not fetched again).

        [Fact]
        public async Task FailureWhileStoringLeavesNothingBehind()
        {

            List<PlayerGameLine> Duplicated=new List<PlayerGameLine> { GetLines("M1", Start)[0], GetLines("M1", Start)[0] };

            await Assert.ThrowsAsync<SqliteException>(()=>Repository.SetMatchStoredAsync(GetMatch("M1", Start), Duplicated, CancelToken));

            Assert.Equal(0, GetCount("matches"));
            Assert.Equal(0, GetCount("game_lines"));

        }// The same player twice breaks the primary key: the whole game is rolled back.

    }

}
