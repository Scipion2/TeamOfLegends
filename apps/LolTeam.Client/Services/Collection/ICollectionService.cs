// Runs the collection of games and reports how it goes.
using System;
using System.Threading;
using System.Threading.Tasks;

namespace LolTeam.Client.Services.Collection
{

    public interface ICollectionService
    {

        CollectionStatus Status { get; }// Current state.

        event EventHandler? StatusChanged;// Raised when the state or the count changes.

        Task<CollectionStatus> RunAsync(CancellationToken CancelToken);// Collects the new games; never throws for a server or file problem, the status says what happened. A second call while running returns at once.

        Task<DateTimeOffset?> GetLastSuccessAsync(CancellationToken CancelToken);// Start time of the last collection that completed, or null.

    }

}
