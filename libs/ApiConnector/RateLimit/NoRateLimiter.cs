// Rate limiter that never waits.
using System;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Abstractions;

namespace ApiConnector.RateLimit
{

    public sealed class NoRateLimiter : IRateLimiter
    {

        public Task WaitForSlotAsync(string Key, CancellationToken CancelToken)
        {

            return Task.CompletedTask;

        }// Always free.

        public void SetRetryAfter(string Key, TimeSpan Delay)
        {

        }// Ignored.

    }

}
