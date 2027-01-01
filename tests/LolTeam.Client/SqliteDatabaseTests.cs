// Tests of the database file and its migrations, on a temporary file.
using System;
using System.Globalization;
using LolTeam.Client.LocalData;
using LolTeam.Client.Tests.Support;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class SqliteDatabaseTests
    {

        private static bool GetTableExists(SqliteDatabase Database, string Name)
        {

            using SqliteConnection Connection=Database.GetConnection();
            using SqliteCommand Command=Connection.CreateCommand();

            Command.CommandText="SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name";
            Command.Parameters.AddWithValue("$name", Name);

            return Convert.ToInt32(Command.ExecuteScalar(), CultureInfo.InvariantCulture)==1;

        }// True when the table exists.

        [Fact]
        public void NewFileHasVersionZeroAndIsCreatedInMissingFolders()
        {

            using TemporaryFolder Folder=new TemporaryFolder();
            SqliteDatabase Database=new SqliteDatabase(Folder.GetFile("a/b/data.db"));

            Assert.Equal(0, Database.GetVersion());
            Assert.True(System.IO.File.Exists(Folder.GetFile("a/b/data.db")));

        }// The folder does not have to exist.

        [Fact]
        public void MigrationCreatesTheTablesAndSetsTheVersion()
        {

            using TemporaryFolder Folder=new TemporaryFolder();
            SqliteDatabase Database=new SqliteDatabase(Folder.GetFile("data.db"));

            Database.SetMigrated();

            Assert.Equal(SqliteDatabase.GetLatestVersion(), Database.GetVersion());
            Assert.True(GetTableExists(Database, "matches"));
            Assert.True(GetTableExists(Database, "game_lines"));
            Assert.True(GetTableExists(Database, "checkpoints"));

        }// Step 1.

        [Fact]
        public void MigratingTwiceChangesNothingAndKeepsTheData()
        {

            using TemporaryFolder Folder=new TemporaryFolder();
            SqliteDatabase Database=new SqliteDatabase(Folder.GetFile("data.db"));

            Database.SetMigrated();

            using(SqliteConnection Connection=Database.GetConnection())
            using(SqliteCommand Command=Connection.CreateCommand())
            {

                Command.CommandText="INSERT INTO checkpoints (name, token) VALUES ('a', 'b')";
                Command.ExecuteNonQuery();

            }

            Database.SetMigrated();

            using SqliteConnection Check=Database.GetConnection();
            using SqliteCommand Count=Check.CreateCommand();

            Count.CommandText="SELECT COUNT(*) FROM checkpoints";

            Assert.Equal(1, Convert.ToInt32(Count.ExecuteScalar(), CultureInfo.InvariantCulture));

        }// A restart must not erase anything.

        [Fact]
        public void DatabaseFromANewerVersionIsRefused()
        {

            using TemporaryFolder Folder=new TemporaryFolder();
            SqliteDatabase Database=new SqliteDatabase(Folder.GetFile("data.db"));

            using(SqliteConnection Connection=Database.GetConnection())
            using(SqliteCommand Command=Connection.CreateCommand())
            {

                Command.CommandText="PRAGMA user_version = 99";
                Command.ExecuteNonQuery();

            }

            InvalidOperationException Failure=Assert.Throws<InvalidOperationException>(()=>Database.SetMigrated());

            Assert.Contains("99", Failure.Message, StringComparison.Ordinal);

        }// An old application must not damage a newer database.

        [Fact]
        public void FileIsReleasedAfterUse()
        {

            using TemporaryFolder Folder=new TemporaryFolder();
            SqliteDatabase Database=new SqliteDatabase(Folder.GetFile("data.db"));

            Database.SetMigrated();
            System.IO.File.Delete(Folder.GetFile("data.db"));

            Assert.False(System.IO.File.Exists(Folder.GetFile("data.db")));

        }// The user can move or delete the database (on Windows an open file cannot be deleted).

    }

}
