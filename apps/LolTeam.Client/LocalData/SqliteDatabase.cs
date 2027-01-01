// The SQLite file: creates it, opens connections, and brings its structure up to date with the migrations.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using LolTeam.Client.LocalData.Migrations;
using Microsoft.Data.Sqlite;

namespace LolTeam.Client.LocalData
{

    public sealed class SqliteDatabase
    {

        private static readonly List<IMigration> Migrations=new List<IMigration> { new Migration001(), new Migration002() };

        private readonly string ConnectionString;

        public SqliteDatabase(string DatabasePath)
        {

            this.DatabasePath=DatabasePath;

            // Pooling is off: a closed connection releases the file at once (the user may move or delete it).
            ConnectionString=new SqliteConnectionStringBuilder
            {

                DataSource=DatabasePath,
                Mode=SqliteOpenMode.ReadWriteCreate,
                Pooling=false,
                ForeignKeys=true,

            }.ToString();

        }// The path of the database file.

        public string DatabasePath { get; }

        public static int GetLatestVersion()
        {

            return Migrations[Migrations.Count-1].Version;

        }// Structure version the code expects.

        public SqliteConnection GetConnection()
        {

            string? Folder=Path.GetDirectoryName(Path.GetFullPath(DatabasePath));

            if(!string.IsNullOrEmpty(Folder))
                Directory.CreateDirectory(Folder);

            SqliteConnection Connection=new SqliteConnection(ConnectionString);

            Connection.Open();

            return Connection;

        }// A new open connection; the caller disposes it.

        public int GetVersion()
        {

            using SqliteConnection Connection=GetConnection();

            return GetVersion(Connection);

        }// Structure version stored in the file (0 for a new file).

        public void SetMigrated()
        {

            using SqliteConnection Connection=GetConnection();

            int Current=GetVersion(Connection);

            if(Current>GetLatestVersion())
                throw new InvalidOperationException("The database was created by a newer version of the application (structure "+Current.ToString(CultureInfo.InvariantCulture)+").");

            for(int Index=0; Index<Migrations.Count; Index++)
            {

                if(Migrations[Index].Version<=Current)
                    continue;

                // One transaction per step: a failing step leaves the database as it was.
                using SqliteTransaction Transaction=Connection.BeginTransaction();

                using(SqliteCommand Command=Connection.CreateCommand())
                {

                    Command.Transaction=Transaction;
                    Command.CommandText=Migrations[Index].Script;
                    Command.ExecuteNonQuery();

                }

                using(SqliteCommand Command=Connection.CreateCommand())
                {

                    Command.Transaction=Transaction;

                    // PRAGMA does not accept parameters; the value is a number from our own list.
                    Command.CommandText="PRAGMA user_version = "+Migrations[Index].Version.ToString(CultureInfo.InvariantCulture);
                    Command.ExecuteNonQuery();

                }

                Transaction.Commit();

            }

        }// Applies the missing steps; does nothing when the structure is up to date.

        private static int GetVersion(SqliteConnection Connection)
        {

            using SqliteCommand Command=Connection.CreateCommand();

            Command.CommandText="PRAGMA user_version";

            return Convert.ToInt32(Command.ExecuteScalar(), CultureInfo.InvariantCulture);

        }// Reads user_version on an open connection.

    }

}
