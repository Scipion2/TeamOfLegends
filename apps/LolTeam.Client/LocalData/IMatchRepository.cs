// Access to the stored games and statistic lines.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Stats.Model;

namespace LolTeam.Client.LocalData
{

    public interface IMatchRepository
    {

        Task<bool> IsMatchStoredAsync(string MatchId, CancellationToken CancelToken);// True when the game is already in the database.

        Task SetMatchStoredAsync(StoredMatch Match, IReadOnlyList<PlayerGameLine> Lines, CancellationToken CancelToken);// Stores a game and its lines in one step, with no opponent; storing the same game again replaces it (no duplicate).

        Task SetMatchStoredAsync(StoredMatch Match, IReadOnlyList<PlayerGameLine> Lines, IReadOnlyList<StoredOpponent> Opponents, CancellationToken CancelToken);// Stores a game, its lines and its opponents in one step; storing the same game again replaces all three.

        Task<IReadOnlyList<StoredOpponent>> GetOpponentsAsync(string MatchId, CancellationToken CancelToken);// Opponents of a game in lineup order; empty when none were stored.

        Task<IReadOnlyList<PlayerGameLine>> GetLinesAsync(DateTimeOffset? FirstDate, DateTimeOffset? LastDate, CancellationToken CancelToken);// Lines of the games between two dates (both included); other filters are applied by the statistics code.

        Task<string?> GetRawJsonAsync(string MatchId, CancellationToken CancelToken);// Raw JSON of a game, or null when it is unknown.

        Task<IReadOnlyList<string>> GetOutdatedMatchIdsAsync(int LinesVersion, CancellationToken CancelToken);// Games whose lines were built with another version of the line format.

        Task SetLinesReplacedAsync(string MatchId, int LinesVersion, IReadOnlyList<PlayerGameLine> Lines, CancellationToken CancelToken);// Replaces the lines of a game after they were rebuilt from its raw JSON.

    }

}
