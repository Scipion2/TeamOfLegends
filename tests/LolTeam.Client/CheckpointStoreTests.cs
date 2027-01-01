// Tests of the small named values kept in the database.
using System;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Client.LocalData;
using LolTeam.Client.Tests.Support;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class CheckpointStoreTests
    {

        private readonly CancellationToken CancelToken=TestContext.Current.CancellationToken;

        [Fact]
        public async Task ValueIsStoredReplacedAndForgotten()
        {

            using TemporaryFolder Folder=new TemporaryFolder();
            SqliteDatabase Database=new SqliteDatabase(Folder.GetFile("data.db"));

            Database.SetMigrated();

            SqliteCheckpointStore Store=new SqliteCheckpointStore(Database);

            Assert.Null(await Store.GetResumeTokenAsync("a", CancelToken));

            await Store.SetResumeTokenAsync("a", "one", CancelToken);
            await Store.SetResumeTokenAsync("b", "other", CancelToken);

            Assert.Equal("one", await Store.GetResumeTokenAsync("a", CancelToken));

            await Store.SetResumeTokenAsync("a", "two", CancelToken);

            Assert.Equal("two", await Store.GetResumeTokenAsync("a", CancelToken));
            Assert.Equal("other", await Store.GetResumeTokenAsync("b", CancelToken));

            await Store.SetResumeTokenAsync("a", null, CancelToken);

            Assert.Null(await Store.GetResumeTokenAsync("a", CancelToken));
            Assert.Equal("other", await Store.GetResumeTokenAsync("b", CancelToken));

        }// Each name is independent; null forgets.

    }

}
