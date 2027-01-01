// Settings of a pipeline run: checkpoint name and retry behaviour.
using System;

namespace ApiDataBridge.Model
{

    public sealed record PipelineOptions
    {

        // Name of the pipeline, used as key in the checkpoint store.
        public required string Name { get; init; }

        // Number of consecutive failed attempts tolerated before the run fails.
        public int MaxRetries { get; init; }=5;

        // Delay before the first retry.
        public TimeSpan InitialDelay { get; init; }=TimeSpan.FromSeconds(1);

        // Upper bound of any retry delay.
        public TimeSpan MaxDelay { get; init; }=TimeSpan.FromSeconds(60);

        // Each new retry waits this many times longer than the previous one.
        public double BackoffFactor { get; init; }=2.0;

        // Random variation applied to each delay (0.2 means plus or minus 20 percent).
        public double JitterRatio { get; init; }=0.2;

        // Decides whether an error deserves a new attempt.
        public Func<Exception, bool> RetryFilter { get; init; }=IsRetryableByDefault;

        public static bool IsRetryableByDefault(Exception Error)
        {

            return Error is not OperationCanceledException && Error is not ArgumentException;

        }// Default filter: everything is retried except cancellations and programming errors on arguments.

    }

}
