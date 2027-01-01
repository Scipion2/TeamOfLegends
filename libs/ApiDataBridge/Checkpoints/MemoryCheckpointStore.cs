// Checkpoint store kept in memory only: lost when the process ends (tests, one-shot runs).
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using ApiDataBridge.Abstractions;

namespace ApiDataBridge.Checkpoints
{

    public sealed class MemoryCheckpointStore : ICheckpointStore
    {

        private readonly ConcurrentDictionary<string, string> Tokens=new ConcurrentDictionary<string, string>();

        public Task<string?> GetResumeTokenAsync(string PipelineName, CancellationToken CancelToken)
        {

            CancelToken.ThrowIfCancellationRequested();

            string? Token=Tokens.TryGetValue(PipelineName, out string? Found) ? Found : null;

            return Task.FromResult(Token);

        }// Returns the stored token, or null.

        public Task SetResumeTokenAsync(string PipelineName, string? ResumeToken, CancellationToken CancelToken)
        {

            CancelToken.ThrowIfCancellationRequested();

            if(ResumeToken is null)
                Tokens.TryRemove(PipelineName, out string? Removed);
            else
                Tokens[PipelineName]=ResumeToken;

            return Task.CompletedTask;

        }// Stores the token, or removes it when null.

    }

}
