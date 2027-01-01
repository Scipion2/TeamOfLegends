// Remembers small named values (for example the date of the last successful collection) in the checkpoints table.
using System;
using System.Threading;
using System.Threading.Tasks;
using ApiDataBridge.Abstractions;
using Microsoft.Data.Sqlite;

namespace LolTeam.Client.LocalData
{

    public sealed class SqliteCheckpointStore : ICheckpointStore
    {

        private readonly SqliteDatabase Database;

        public SqliteCheckpointStore(SqliteDatabase Database)
        {

            this.Database=Database;

        }// The database to use; its structure must already be migrated.

        public async Task<string?> GetResumeTokenAsync(string PipelineName, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteCommand Command=Connection.CreateCommand();

            Command.CommandText="SELECT token FROM checkpoints WHERE name = $name";
            Command.Parameters.AddWithValue("$name", PipelineName);

            return await Command.ExecuteScalarAsync(CancelToken) as string;

        }// The stored value, or null.

        public async Task SetResumeTokenAsync(string PipelineName, string? ResumeToken, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteCommand Command=Connection.CreateCommand();

            if(ResumeToken is null)
            {

                Command.CommandText="DELETE FROM checkpoints WHERE name = $name";
                Command.Parameters.AddWithValue("$name", PipelineName);

            }
            else
            {

                Command.CommandText="INSERT OR REPLACE INTO checkpoints (name, token) VALUES ($name, $token)";
                Command.Parameters.AddWithValue("$name", PipelineName);
                Command.Parameters.AddWithValue("$token", ResumeToken);

            }

            await Command.ExecuteNonQueryAsync(CancelToken);

        }// Replaces the value; null forgets it.

    }

}
