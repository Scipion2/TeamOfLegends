// SQLite implementation of the storage of the team members' ranks.
using System;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Contracts.Enums;
using Microsoft.Data.Sqlite;

namespace LolTeam.Client.LocalData
{

    public sealed class SqliteMemberRankRepository : IMemberRankRepository
    {

        private readonly SqliteDatabase Database;

        public SqliteMemberRankRepository(SqliteDatabase Database)
        {

            this.Database=Database;

        }// The database to use; its structure must already be migrated.

        public async Task<StoredRank?> GetRankAsync(string Puuid, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteCommand Command=Connection.CreateCommand();

            Command.CommandText="SELECT tier, division, league_points, read_at FROM member_ranks WHERE puuid = $puuid";
            Command.Parameters.AddWithValue("$puuid", Puuid);

            await using SqliteDataReader Reader=await Command.ExecuteReaderAsync(CancelToken);

            if(!await Reader.ReadAsync(CancelToken))
                return null;

            return new StoredRank(Enum.Parse<RankTier>(Reader.GetString(0)), Reader.GetInt32(1), Reader.GetInt32(2), DateTimeOffset.FromUnixTimeMilliseconds(Reader.GetInt64(3)));

        }// Reads the rank of a member, or null.

        public async Task SetRankStoredAsync(string Puuid, StoredRank Rank, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteCommand Command=Connection.CreateCommand();

            Command.CommandText="INSERT OR REPLACE INTO member_ranks (puuid, tier, division, league_points, read_at) VALUES ($puuid, $tier, $division, $points, $read)";
            Command.Parameters.AddWithValue("$puuid", Puuid);
            Command.Parameters.AddWithValue("$tier", Rank.Tier.ToString());
            Command.Parameters.AddWithValue("$division", Rank.Division);
            Command.Parameters.AddWithValue("$points", Rank.LeaguePoints);
            Command.Parameters.AddWithValue("$read", Rank.ReadAt.ToUnixTimeMilliseconds());

            await Command.ExecuteNonQueryAsync(CancelToken);

        }// Stores the rank, replacing the previous one of the same member.

    }

}
