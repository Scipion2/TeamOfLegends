// Computes the delay before each retry (exponential backoff, capped, with random jitter).
using System;
using ApiDataBridge.Model;

namespace ApiDataBridge.Engine
{

    public sealed class RetryPolicy
    {

        private readonly PipelineOptions Options;
        private readonly Func<double> RandomSource;

        // RandomSource returns a number between 0 and 1; it is injectable so that tests are deterministic.
        public RetryPolicy(PipelineOptions Options, Func<double>? RandomSource=null)
        {

            this.Options=Options;
            this.RandomSource=RandomSource??new Func<double>(Random.Shared.NextDouble);

        }// Stores the options and the random source.

        public TimeSpan GetDelay(int AttemptNumber)
        {

            if(AttemptNumber<1)
                throw new ArgumentOutOfRangeException(nameof(AttemptNumber), "The attempt number starts at 1.");

            double GrownTicks=Options.InitialDelay.Ticks*Math.Pow(Options.BackoffFactor, AttemptNumber-1);
            double CappedTicks=Math.Min(GrownTicks, Options.MaxDelay.Ticks);

            // A random value of 0.5 gives a factor of exactly 1 (no jitter).
            double JitterFactor=1.0+(((RandomSource()*2.0)-1.0)*Options.JitterRatio);
            double JitteredTicks=Math.Clamp(CappedTicks*JitterFactor, 0.0, Options.MaxDelay.Ticks);

            return TimeSpan.FromTicks((long)JitteredTicks);

        }// Delay to wait before the given retry (1 = first retry), never longer than MaxDelay.

        public bool IsRetryable(Exception Error)
        {

            return Options.RetryFilter(Error);

        }// True when the error deserves a new attempt according to the options.

    }

}
