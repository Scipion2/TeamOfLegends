// Reads the statistic lines from the local SQLite database chosen in the settings.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Client.LocalData;
using LolTeam.Stats.Model;

namespace LolTeam.Client.Services.Stats
{

    public sealed class SqliteStatsSource : IStatsSource
    {

        private readonly ISettingsStore Settings;

        public SqliteStatsSource(ISettingsStore Settings)
        {

            this.Settings=Settings;

        }// The settings tell where the database is.

        public async Task<IReadOnlyList<PlayerGameLine>> GetLinesAsync(DateTimeOffset? FirstDate, DateTimeOffset? LastDate, CancellationToken CancelToken)
        {

            string Path=Settings.GetSettings().DatabasePath;

            // No file yet means no collection yet: nothing to show (and no empty database is created by looking).
            if(string.IsNullOrWhiteSpace(Path) || !File.Exists(Path))
                return new List<PlayerGameLine>();

            // The database calls are synchronous: they run away from the screen thread.
            return await Task.Run(async ()=>
            {

                SqliteDatabase Database=new SqliteDatabase(Path);

                Database.SetMigrated();

                return await new SqliteMatchRepository(Database).GetLinesAsync(FirstDate, LastDate, CancelToken);

            }, CancelToken);

        }// Opens the database, brings it up to date, and reads the lines.

        public async Task<IReadOnlyList<StoredOpponent>> GetOpponentsAsync(string MatchId, CancellationToken CancelToken)
        {

            string Path=Settings.GetSettings().DatabasePath;

            if(string.IsNullOrWhiteSpace(Path) || !File.Exists(Path))
                return new List<StoredOpponent>();

            return await Task.Run(async ()=>
            {

                SqliteDatabase Database=new SqliteDatabase(Path);

                Database.SetMigrated();

                return await new SqliteMatchRepository(Database).GetOpponentsAsync(MatchId, CancelToken);

            }, CancelToken);

        }// Opens the database and reads the opponents of one game.

    }

}
