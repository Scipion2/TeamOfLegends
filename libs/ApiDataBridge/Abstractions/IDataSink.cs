// Contract of a data sink that stores batches of items.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ApiDataBridge.Abstractions
{

    public interface IDataSink<TItem>
    {

        // Writes one batch. Must be idempotent: after a failure the same batch can be written again.
        Task SetBatchAsync(IReadOnlyList<TItem> Items, CancellationToken CancelToken);

    }

}
