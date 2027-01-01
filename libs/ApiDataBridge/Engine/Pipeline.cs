// Moves batches from a source to a sink, stores a checkpoint after each written batch, and retries failures with backoff.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ApiDataBridge.Abstractions;
using ApiDataBridge.Model;

namespace ApiDataBridge.Engine
{

    public sealed class Pipeline<TItem>
    {

        private readonly IDataSource<TItem> Source;
        private readonly IDataSink<TItem> Sink;
        private readonly ICheckpointStore Checkpoints;
        private readonly PipelineOptions Options;
        private readonly RetryPolicy Retry;
        private readonly Func<TimeSpan, CancellationToken, Task> DelayFunction;

        // DelayFunction and RandomSource are injectable so that tests run instantly and deterministically.
        public Pipeline(
            IDataSource<TItem> Source,
            IDataSink<TItem> Sink,
            ICheckpointStore Checkpoints,
            PipelineOptions Options,
            Func<TimeSpan, CancellationToken, Task>? DelayFunction=null,
            Func<double>? RandomSource=null)
        {

            this.Source=Source;
            this.Sink=Sink;
            this.Checkpoints=Checkpoints;
            this.Options=Options;
            this.Retry=new RetryPolicy(Options, RandomSource);
            this.DelayFunction=DelayFunction??Task.Delay;

        }// Stores the collaborators.

        public async Task<PipelineResult> RunAsync(IProgress<PipelineProgress>? Progress, CancellationToken CancelToken)
        {

            int BatchesWritten=0;
            long ItemsWritten=0;
            int ConsecutiveFailures=0;
            string? LastResumeToken=null;

            try
            {

                LastResumeToken=await Checkpoints.GetResumeTokenAsync(Options.Name, CancelToken).ConfigureAwait(false);

                for(;;)
                {

                    try
                    {

                        await foreach(DataBatch<TItem> Batch in Source.GetBatchesAsync(LastResumeToken, CancelToken).WithCancellation(CancelToken).ConfigureAwait(false))
                        {

                            if(Batch.Items.Count>0)
                                await Sink.SetBatchAsync(Batch.Items, CancelToken).ConfigureAwait(false);

                            // The token is stored only after the batch is safely written.
                            if(Batch.NextResumeToken is not null)
                            {

                                await Checkpoints.SetResumeTokenAsync(Options.Name, Batch.NextResumeToken, CancelToken).ConfigureAwait(false);
                                LastResumeToken=Batch.NextResumeToken;

                            }

                            BatchesWritten++;
                            ItemsWritten+=Batch.Items.Count;
                            ConsecutiveFailures=0;

                            Progress?.Report(new PipelineProgress(BatchesWritten, ItemsWritten, LastResumeToken));

                        }

                        return new PipelineResult(PipelineStatus.Completed, BatchesWritten, ItemsWritten, LastResumeToken, null);

                    }
                    catch(OperationCanceledException) when(CancelToken.IsCancellationRequested)
                    {

                        return new PipelineResult(PipelineStatus.Cancelled, BatchesWritten, ItemsWritten, LastResumeToken, null);

                    }
                    catch(Exception Error)
                    {

                        ConsecutiveFailures++;

                        if(ConsecutiveFailures>Options.MaxRetries || !Retry.IsRetryable(Error))
                            return new PipelineResult(PipelineStatus.Failed, BatchesWritten, ItemsWritten, LastResumeToken, Error);

                        // The next attempt resumes after the last stored token; the sink must tolerate a repeated batch.
                        await DelayFunction(Retry.GetDelay(ConsecutiveFailures), CancelToken).ConfigureAwait(false);

                    }

                }

            }
            catch(OperationCanceledException) when(CancelToken.IsCancellationRequested)
            {

                return new PipelineResult(PipelineStatus.Cancelled, BatchesWritten, ItemsWritten, LastResumeToken, null);

            }
            catch(Exception Error)
            {

                // Reached when the checkpoint store itself fails (first read), which no retry can fix.
                return new PipelineResult(PipelineStatus.Failed, BatchesWritten, ItemsWritten, LastResumeToken, Error);

            }

        }// Runs until the source is exhausted, the caller cancels, or a failure cannot be recovered. Never throws for source or sink errors.

    }

}
