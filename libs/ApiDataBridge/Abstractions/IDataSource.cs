// Contract of a data source that produces batches of items and can resume after a given token.
using System;
using System.Collections.Generic;
using System.Threading;
using ApiDataBridge.Model;

namespace ApiDataBridge.Abstractions
{

    public interface IDataSource<TItem>
    {

        // Returns the batches that follow the given resume token (null means from the beginning).
        IAsyncEnumerable<DataBatch<TItem>> GetBatchesAsync(string? ResumeToken, CancellationToken CancelToken);

    }

}
