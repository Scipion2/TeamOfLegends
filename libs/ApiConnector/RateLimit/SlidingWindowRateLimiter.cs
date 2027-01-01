// Sliding window rate limiter with several rules per key (for example 20 per second and 100 per 2 minutes), honouring Retry-After.
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Abstractions;

namespace ApiConnector.RateLimit
{

    public sealed class SlidingWindowRateLimiter : IRateLimiter
    {

        private sealed class KeyState
        {

            public List<DateTimeOffset> Timestamps { get; }=new List<DateTimeOffset>();
            public DateTimeOffset BlockedUntil { get; set; }=DateTimeOffset.MinValue;

        }// Request history and block deadline of one key.

        private readonly IReadOnlyList<RateLimitRule> Rules;
        private readonly TimeProvider Time;
        private readonly Func<TimeSpan, CancellationToken, Task> DelayFunction;
        private readonly TimeSpan LongestWindow;
        private readonly ConcurrentDictionary<string, KeyState> States=new ConcurrentDictionary<string, KeyState>();

        // DelayFunction is injectable so that tests can advance a simulated clock instead of really waiting.
        public SlidingWindowRateLimiter(IReadOnlyList<RateLimitRule> Rules, TimeProvider? Time=null, Func<TimeSpan, CancellationToken, Task>? DelayFunction=null)
        {

            if(Rules.Count==0)
                throw new ArgumentException("At least one rule is required.", nameof(Rules));

            TimeSpan Longest=TimeSpan.Zero;

            for(int Index=0; Index<Rules.Count; Index++)
            {

                if(Rules[Index].MaxRequests<1 || Rules[Index].Window<=TimeSpan.Zero)
                    throw new ArgumentException("Each rule needs a positive request count and a positive window.", nameof(Rules));

                if(Rules[Index].Window>Longest)
                    Longest=Rules[Index].Window;

            }

            this.Rules=Rules;
            this.Time=Time??TimeProvider.System;
            this.LongestWindow=Longest;
            this.DelayFunction=DelayFunction??((Delay, Token)=>Task.Delay(Delay, this.Time, Token));

        }// Checks the rules and stores the collaborators.

        public async Task WaitForSlotAsync(string Key, CancellationToken CancelToken)
        {

            KeyState State=States.GetOrAdd(Key, new KeyState());

            for(;;)
            {

                CancelToken.ThrowIfCancellationRequested();

                TimeSpan Wait;

                lock(State)
                {

                    DateTimeOffset Now=Time.GetUtcNow();

                    Wait=GetWait(State, Now);

                    if(Wait<=TimeSpan.Zero)
                    {

                        State.Timestamps.Add(Now);

                        return;

                    }

                }

                await DelayFunction(Wait, CancelToken).ConfigureAwait(false);

            }

        }// Waits until every rule and any Retry-After allow one more request, then records it.

        public void SetRetryAfter(string Key, TimeSpan Delay)
        {

            KeyState State=States.GetOrAdd(Key, new KeyState());

            lock(State)
            {

                DateTimeOffset Until=Time.GetUtcNow()+Delay;

                if(Until>State.BlockedUntil)
                    State.BlockedUntil=Until;

            }

        }// Blocks the key until now plus the delay (never shortens an existing block).

        private TimeSpan GetWait(KeyState State, DateTimeOffset Now)
        {

            // Forget what no rule can still count.
            State.Timestamps.RemoveAll(Timestamp=>Timestamp<=Now-LongestWindow);

            TimeSpan Longest=State.BlockedUntil>Now ? State.BlockedUntil-Now : TimeSpan.Zero;

            for(int RuleIndex=0; RuleIndex<Rules.Count; RuleIndex++)
            {

                RateLimitRule Rule=Rules[RuleIndex];
                DateTimeOffset WindowStart=Now-Rule.Window;

                // Timestamps are in chronological order: the ones inside the window are the last ones.
                int InWindow=0;

                for(int Index=State.Timestamps.Count-1; Index>=0 && State.Timestamps[Index]>WindowStart; Index--)
                    InWindow++;

                if(InWindow<Rule.MaxRequests)
                    continue;

                // The slot frees when the oldest request that blocks us leaves the window.
                DateTimeOffset BlockingTimestamp=State.Timestamps[State.Timestamps.Count-InWindow+(InWindow-Rule.MaxRequests)];
                TimeSpan RuleWait=(BlockingTimestamp+Rule.Window)-Now;

                if(RuleWait>Longest)
                    Longest=RuleWait;

            }

            return Longest;

        }// Time to wait before one more request is allowed (zero or less means now).

    }

}
