// Test sink: records every written batch and can be told to cancel or fail.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ApiDataBridge.Abstractions;

namespace ApiDataBridge.Tests.Support
{

    internal sealed class RecordingSink : IDataSink<int>
    {

        public List<int> WrittenItems { get; }=new List<int>();
        public int BatchesWritten { get; private set; }

        // When set, called after each batch is recorded (lets a test cancel or throw at a precise moment).
        public Action<int>? AfterBatch { get; set; }

        public Task SetBatchAsync(IReadOnlyList<int> Items, CancellationToken CancelToken)
        {

            CancelToken.ThrowIfCancellationRequested();

            WrittenItems.AddRange(Items);
            BatchesWritten++;
            AfterBatch?.Invoke(BatchesWritten);

            return Task.CompletedTask;

        }// Records the batch, then runs the optional hook.

    }

}
