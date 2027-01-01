// Contract of the store that remembers how far each pipeline went.
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ApiDataBridge.Abstractions
{

    public interface ICheckpointStore
    {

        // Returns the last stored resume token of the pipeline, or null when nothing was stored yet.
        Task<string?> GetResumeTokenAsync(string PipelineName, CancellationToken CancelToken);

        // Stores the resume token of the pipeline, replacing the previous one; null forgets it, so the next run starts from the beginning.
        Task SetResumeTokenAsync(string PipelineName, string? ResumeToken, CancellationToken CancelToken);

    }

}
