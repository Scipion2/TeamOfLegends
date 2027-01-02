// Where the statistics screens read the stored statistic lines from.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Client.LocalData;
using LolTeam.Stats.Model;

namespace LolTeam.Client.Services.Stats
{

    public interface IStatsSource
    {

        Task<IReadOnlyList<PlayerGameLine>> GetLinesAsync(DateTimeOffset? FirstDate, DateTimeOffset? LastDate, CancellationToken CancelToken);// Lines of the games between two dates, both included (null = no limit); empty when no database exists yet.

        Task<IReadOnlyList<StoredOpponent>> GetOpponentsAsync(string MatchId, CancellationToken CancelToken);// Opponents of one game in lineup order; empty when none were stored or no database exists.

    }

}
