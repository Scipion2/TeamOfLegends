// SQLite implementation of the game storage.
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Model;
using Microsoft.Data.Sqlite;

namespace LolTeam.Client.LocalData
{

    public sealed class SqliteMatchRepository : IMatchRepository
    {

        private static readonly JsonSerializerOptions LineOptions=new JsonSerializerOptions
        {

            Converters={ new JsonStringEnumConverter() },

        };

        private readonly SqliteDatabase Database;

        public SqliteMatchRepository(SqliteDatabase Database)
        {

            this.Database=Database;

        }// The database to use; its structure must already be migrated.

        public async Task<bool> IsMatchStoredAsync(string MatchId, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteCommand Command=Connection.CreateCommand();

            Command.CommandText="SELECT 1 FROM matches WHERE match_id = $id";
            Command.Parameters.AddWithValue("$id", MatchId);

            return await Command.ExecuteScalarAsync(CancelToken) is not null;

        }// Looks the game up by its identifier.

        public async Task SetMatchStoredAsync(StoredMatch Match, IReadOnlyList<PlayerGameLine> Lines, CancellationToken CancelToken)
        {

            await SetMatchStoredAsync(Match, Lines, new List<StoredOpponent>(), CancelToken);

        }// A game without opponents.

        public async Task SetMatchStoredAsync(StoredMatch Match, IReadOnlyList<PlayerGameLine> Lines, IReadOnlyList<StoredOpponent> Opponents, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteTransaction Transaction=(SqliteTransaction)await Connection.BeginTransactionAsync(CancelToken);

            // Replacing a game removes its old lines first (ON DELETE CASCADE): storing twice gives the same result as once.
            await SetExecutedAsync(Connection, Transaction, "DELETE FROM matches WHERE match_id = $id", CancelToken, ("$id", Match.MatchId));

            await SetExecutedAsync(
                Connection,
                Transaction,
                "INSERT INTO matches (match_id, platform, game_start, queue_id, duration_seconds, lines_version, raw_json) VALUES ($id, $platform, $start, $queue, $duration, $version, $raw)",
                CancelToken,
                ("$id", Match.MatchId),
                ("$platform", Match.Platform),
                ("$start", Match.GameStart.ToUnixTimeMilliseconds()),
                ("$queue", Match.QueueId),
                ("$duration", Match.DurationSeconds),
                ("$version", Match.LinesVersion),
                ("$raw", Match.RawJson));

            await SetLinesInsertedAsync(Connection, Transaction, Match.MatchId, Lines, CancelToken);
            await SetOpponentsInsertedAsync(Connection, Transaction, Match.MatchId, Opponents, CancelToken);
            await Transaction.CommitAsync(CancelToken);

        }// One transaction: the game, its lines and its opponents are stored together or not at all.

        public async Task<IReadOnlyList<StoredOpponent>> GetOpponentsAsync(string MatchId, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteCommand Command=Connection.CreateCommand();

            Command.CommandText="SELECT slot, position, champion_name, rank_tier, rank_division, rank_league_points, rank_read_at FROM match_opponents WHERE match_id = $id ORDER BY slot";
            Command.Parameters.AddWithValue("$id", MatchId);

            List<StoredOpponent> Opponents=new List<StoredOpponent>();

            await using SqliteDataReader Reader=await Command.ExecuteReaderAsync(CancelToken);

            for(;await Reader.ReadAsync(CancelToken);)
            {

                StoredRank? Rank=null;

                // A rank that was not read has no tier.
                if(!Reader.IsDBNull(3))
                    Rank=new StoredRank(Enum.Parse<RankTier>(Reader.GetString(3)), Reader.GetInt32(4), Reader.GetInt32(5), DateTimeOffset.FromUnixTimeMilliseconds(Reader.GetInt64(6)));

                Opponents.Add(new StoredOpponent(Reader.GetInt32(0), Enum.Parse<GamePosition>(Reader.GetString(1)), Reader.GetString(2), Rank));

            }

            return Opponents;

        }// Reads the opponents of a game.

        private static async Task SetOpponentsInsertedAsync(SqliteConnection Connection, SqliteTransaction Transaction, string MatchId, IReadOnlyList<StoredOpponent> Opponents, CancellationToken CancelToken)
        {

            for(int Index=0; Index<Opponents.Count; Index++)
            {

                StoredOpponent Opponent=Opponents[Index];
                StoredRank? Rank=Opponent.Rank;

                await SetExecutedAsync(
                    Connection,
                    Transaction,
                    "INSERT INTO match_opponents (match_id, slot, position, champion_name, rank_tier, rank_division, rank_league_points, rank_read_at) VALUES ($id, $slot, $position, $champion, $tier, $division, $points, $read)",
                    CancelToken,
                    ("$id", MatchId),
                    ("$slot", Opponent.Slot),
                    ("$position", Opponent.Position.ToString()),
                    ("$champion", Opponent.ChampionName),
                    ("$tier", Rank is null ? DBNull.Value : (object)Rank.Tier.ToString()),
                    ("$division", Rank is null ? DBNull.Value : (object)Rank.Division),
                    ("$points", Rank is null ? DBNull.Value : (object)Rank.LeaguePoints),
                    ("$read", Rank is null ? DBNull.Value : (object)Rank.ReadAt.ToUnixTimeMilliseconds()));

            }

        }// Inserts the opponents of a game.

        public async Task<IReadOnlyList<PlayerGameLine>> GetLinesAsync(DateTimeOffset? FirstDate, DateTimeOffset? LastDate, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteCommand Command=Connection.CreateCommand();

            Command.CommandText="SELECT line_json FROM game_lines WHERE game_start >= $from AND game_start <= $to ORDER BY game_start, match_id, puuid";
            Command.Parameters.AddWithValue("$from", FirstDate?.ToUnixTimeMilliseconds()??long.MinValue);
            Command.Parameters.AddWithValue("$to", LastDate?.ToUnixTimeMilliseconds()??long.MaxValue);

            List<PlayerGameLine> Lines=new List<PlayerGameLine>();

            await using SqliteDataReader Reader=await Command.ExecuteReaderAsync(CancelToken);

            for(;await Reader.ReadAsync(CancelToken);)
            {

                PlayerGameLine? Line=JsonSerializer.Deserialize<PlayerGameLine>(Reader.GetString(0), LineOptions);

                if(Line is not null)
                    Lines.Add(Line);

            }

            return Lines;

        }// Lines in date order.

        public async Task<string?> GetRawJsonAsync(string MatchId, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteCommand Command=Connection.CreateCommand();

            Command.CommandText="SELECT raw_json FROM matches WHERE match_id = $id";
            Command.Parameters.AddWithValue("$id", MatchId);

            return await Command.ExecuteScalarAsync(CancelToken) as string;

        }// The stored text, unchanged.

        public async Task<IReadOnlyList<string>> GetOutdatedMatchIdsAsync(int LinesVersion, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteCommand Command=Connection.CreateCommand();

            Command.CommandText="SELECT match_id FROM matches WHERE lines_version <> $version ORDER BY game_start";
            Command.Parameters.AddWithValue("$version", LinesVersion);

            List<string> Identifiers=new List<string>();

            await using SqliteDataReader Reader=await Command.ExecuteReaderAsync(CancelToken);

            for(;await Reader.ReadAsync(CancelToken);)
                Identifiers.Add(Reader.GetString(0));

            return Identifiers;

        }// Games to rebuild.

        public async Task SetLinesReplacedAsync(string MatchId, int LinesVersion, IReadOnlyList<PlayerGameLine> Lines, CancellationToken CancelToken)
        {

            await using SqliteConnection Connection=Database.GetConnection();
            await using SqliteTransaction Transaction=(SqliteTransaction)await Connection.BeginTransactionAsync(CancelToken);

            await SetExecutedAsync(Connection, Transaction, "DELETE FROM game_lines WHERE match_id = $id", CancelToken, ("$id", MatchId));
            await SetExecutedAsync(Connection, Transaction, "UPDATE matches SET lines_version = $version WHERE match_id = $id", CancelToken, ("$id", MatchId), ("$version", LinesVersion));
            await SetLinesInsertedAsync(Connection, Transaction, MatchId, Lines, CancelToken);
            await Transaction.CommitAsync(CancelToken);

        }// The old lines are removed and the new ones stored, in one transaction.

        private static async Task SetLinesInsertedAsync(SqliteConnection Connection, SqliteTransaction Transaction, string MatchId, IReadOnlyList<PlayerGameLine> Lines, CancellationToken CancelToken)
        {

            for(int Index=0; Index<Lines.Count; Index++)
            {

                await SetExecutedAsync(
                    Connection,
                    Transaction,
                    "INSERT INTO game_lines (match_id, puuid, game_start, line_json) VALUES ($id, $puuid, $start, $json)",
                    CancelToken,
                    ("$id", MatchId),
                    ("$puuid", Lines[Index].Puuid),
                    ("$start", Lines[Index].GameStart.ToUnixTimeMilliseconds()),
                    ("$json", JsonSerializer.Serialize(Lines[Index], LineOptions)));

            }

        }// Inserts the lines of a game.

        private static async Task SetExecutedAsync(SqliteConnection Connection, SqliteTransaction Transaction, string Sql, CancellationToken CancelToken, params (string Name, object Value)[] Parameters)
        {

            await using SqliteCommand Command=Connection.CreateCommand();

            Command.Transaction=Transaction;
            Command.CommandText=Sql;

            for(int Index=0; Index<Parameters.Length; Index++)
                Command.Parameters.AddWithValue(Parameters[Index].Name, Parameters[Index].Value);

            await Command.ExecuteNonQueryAsync(CancelToken);

        }// Runs one statement in the transaction.

    }

}
