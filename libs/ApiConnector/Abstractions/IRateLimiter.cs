// Contract of a rate limiter: callers wait for a free slot before each request.
using System;
using System.Threading;
using System.Threading.Tasks;

namespace ApiConnector.Abstractions
{

    public interface IRateLimiter
    {

        // Returns when a request may be sent for this key (for example one key per Riot region).
        Task WaitForSlotAsync(string Key, CancellationToken CancelToken);

        // Blocks the key for the given delay, after the server asked for it (Retry-After).
        void SetRetryAfter(string Key, TimeSpan Delay);

    }

}
