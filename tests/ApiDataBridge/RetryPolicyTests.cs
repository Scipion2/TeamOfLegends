// Tests of the retry delay computation.
using System;
using ApiDataBridge.Engine;
using ApiDataBridge.Model;
using Xunit;

namespace ApiDataBridge.Tests
{

    public sealed class RetryPolicyTests
    {

        private static PipelineOptions GetOptions(double JitterRatio)
        {

            return new PipelineOptions
            {

                Name="test",
                InitialDelay=TimeSpan.FromSeconds(1),
                MaxDelay=TimeSpan.FromSeconds(10),
                BackoffFactor=2.0,
                JitterRatio=JitterRatio,

            };

        }// Builds options with a given jitter.

        [Fact]
        public void DelayGrowsExponentiallyWithoutJitter()
        {

            RetryPolicy Policy=new RetryPolicy(GetOptions(0.0), ()=>0.5);

            Assert.Equal(TimeSpan.FromSeconds(1), Policy.GetDelay(1));
            Assert.Equal(TimeSpan.FromSeconds(2), Policy.GetDelay(2));
            Assert.Equal(TimeSpan.FromSeconds(4), Policy.GetDelay(3));

        }// 1 s, 2 s, 4 s.

        [Fact]
        public void DelayIsCappedByMaxDelay()
        {

            RetryPolicy Policy=new RetryPolicy(GetOptions(0.2), ()=>1.0);

            Assert.Equal(TimeSpan.FromSeconds(10), Policy.GetDelay(20));

        }// Even with the highest jitter the delay never exceeds the cap.

        [Fact]
        public void JitterStaysWithinTheConfiguredRatio()
        {

            RetryPolicy Lowest=new RetryPolicy(GetOptions(0.2), ()=>0.0);
            RetryPolicy Highest=new RetryPolicy(GetOptions(0.2), ()=>1.0);

            Assert.Equal(TimeSpan.FromSeconds(0.8), Lowest.GetDelay(1));
            Assert.Equal(TimeSpan.FromSeconds(1.2), Highest.GetDelay(1));

        }// Plus or minus 20 percent around 1 s.

        [Fact]
        public void AttemptNumberBelowOneIsRejected()
        {

            RetryPolicy Policy=new RetryPolicy(GetOptions(0.0));

            Assert.Throws<ArgumentOutOfRangeException>(()=>Policy.GetDelay(0));

        }// Attempts start at 1.

        [Fact]
        public void DefaultFilterRejectsCancellationAndArgumentErrors()
        {

            RetryPolicy Policy=new RetryPolicy(GetOptions(0.0));

            Assert.True(Policy.IsRetryable(new InvalidOperationException()));
            Assert.False(Policy.IsRetryable(new OperationCanceledException()));
            Assert.False(Policy.IsRetryable(new ArgumentNullException("x")));

        }// Network-like errors are retried, programming errors are not.

    }

}
