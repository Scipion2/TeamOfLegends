// Access to the solo queue rank of the team members. Only the latest rank of each member is kept.
using System;
using System.Threading;
using System.Threading.Tasks;

namespace LolTeam.Client.LocalData
{

    public interface IMemberRankRepository
    {

        Task<StoredRank?> GetRankAsync(string Puuid, CancellationToken CancelToken);// The stored rank of a member, or null when it was never read.

        Task SetRankStoredAsync(string Puuid, StoredRank Rank, CancellationToken CancelToken);// Stores the rank of a member, replacing the previous one.

    }

}
