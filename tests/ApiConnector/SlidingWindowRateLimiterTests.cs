// Tests of the sliding window limiter with a simulated clock.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ApiConnector.RateLimit;
using ApiConnector.Tests.Support;
using Xunit;

namespace ApiConnector.Tests
{

    public sealed class SlidingWindowRateLimiterTests
    {

        private static SlidingWindowRateLimiter GetLimiter(ManualTimeProvider Clock, List<TimeSpan> Delays)
        {

            List<RateLimitRule> Rules=new List<RateLimitRule>
            {

                new RateLimitRule(2, TimeSpan.FromSeconds(1)),
                new RateLimitRule(3, TimeSpan.FromSeconds(10)),

            };

            return new SlidingWindowRateLimiter(Rules, Clock, (Delay, Token)=>
            {

                Delays.Add(Delay);
                Clock.SetAdvance(Delay);

                return Task.CompletedTask;

            });

        }// Two rules: 2 per second and 3 per 10 seconds. Waiting advances the simulated clock.

        [Fact]
        public async Task TwoRulesAreBothRespected()
        {

            ManualTimeProvider Clock=new ManualTimeProvider();
            List<TimeSpan> Delays=new List<TimeSpan>();
            SlidingWindowRateLimiter Limiter=GetLimiter(Clock, Delays);

            await Limiter.WaitForSlotAsync("eu", TestContext.Current.CancellationToken);
            await Limiter.WaitForSlotAsync("eu", TestContext.Current.CancellationToken);

            Assert.Empty(Delays);

            // The third request must wait for the 1 second rule.
            await Limiter.WaitForSlotAsync("eu", TestContext.Current.CancellationToken);

            Assert.Equal(new List<TimeSpan> { TimeSpan.FromSeconds(1) }, Delays);

            // The fourth is allowed by the 1 second rule but blocked by the 10 second rule (first request leaves at 10 s).
            await Limiter.WaitForSlotAsync("eu", TestContext.Current.CancellationToken);

            Assert.Equal(new List<TimeSpan> { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(9) }, Delays);

        }// Waits of 1 s then 9 s, so the fourth request goes out exactly at t = 10 s.

        [Fact]
        public async Task KeysAreIndependent()
        {

            ManualTimeProvider Clock=new ManualTimeProvider();
            List<TimeSpan> Delays=new List<TimeSpan>();
            SlidingWindowRateLimiter Limiter=GetLimiter(Clock, Delays);

            await Limiter.WaitForSlotAsync("eu", TestContext.Current.CancellationToken);
            await Limiter.WaitForSlotAsync("eu", TestContext.Current.CancellationToken);
            await Limiter.WaitForSlotAsync("na", TestContext.Current.CancellationToken);
            await Limiter.WaitForSlotAsync("na", TestContext.Current.CancellationToken);

            Assert.Empty(Delays);

        }// Another region has its own counters.

        [Fact]
        public async Task RetryAfterBlocksTheKey()
        {

            ManualTimeProvider Clock=new ManualTimeProvider();
            List<TimeSpan> Delays=new List<TimeSpan>();
            SlidingWindowRateLimiter Limiter=GetLimiter(Clock, Delays);

            Limiter.SetRetryAfter("eu", TimeSpan.FromSeconds(5));

            await Limiter.WaitForSlotAsync("eu", TestContext.Current.CancellationToken);

            Assert.Equal(new List<TimeSpan> { TimeSpan.FromSeconds(5) }, Delays);

        }// The server asked for 5 seconds of silence.

        [Fact]
        public void RulesMustBeValid()
        {

            Assert.Throws<ArgumentException>(()=>new SlidingWindowRateLimiter(new List<RateLimitRule>()));
            Assert.Throws<ArgumentException>(()=>new SlidingWindowRateLimiter(new List<RateLimitRule> { new RateLimitRule(0, TimeSpan.FromSeconds(1)) }));

        }// No rule, or a rule that allows nothing, is a configuration error.

    }

}
