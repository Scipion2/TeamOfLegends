// A collection service that does nothing but count and answer what the tests say.
using System;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Client.Services.Collection;

namespace LolTeam.Client.Tests.Support
{

    internal sealed class FakeCollectionService : ICollectionService
    {

        public CollectionStatus Status { get; set; }=new CollectionStatus(CollectionState.Idle, 0, null);

        public CollectionStatus NextResult { get; set; }=new CollectionStatus(CollectionState.Completed, 0, null);

        public DateTimeOffset? LastSuccess { get; set; }

        public int RunCount { get; private set; }

        public Exception? LastSuccessFailure { get; set; }

        public event EventHandler? StatusChanged;

        public Task<CollectionStatus> RunAsync(CancellationToken CancelToken)
        {

            RunCount++;
            Status=NextResult;
            StatusChanged?.Invoke(this, EventArgs.Empty);

            if(NextResult.State==CollectionState.Completed)
                LastSuccess=DateTimeOffset.MaxValue;

            return Task.FromResult(NextResult);

        }// Counts the run and gives the prepared result.

        public Task<DateTimeOffset?> GetLastSuccessAsync(CancellationToken CancelToken)
        {

            if(LastSuccessFailure is not null)
                throw LastSuccessFailure;

            return Task.FromResult(LastSuccess);

        }// The prepared date.

        public void SetStatusRaised(CollectionStatus NewStatus)
        {

            Status=NewStatus;
            StatusChanged?.Invoke(this, EventArgs.Empty);

        }// Changes the status and tells the listeners.

    }

}
