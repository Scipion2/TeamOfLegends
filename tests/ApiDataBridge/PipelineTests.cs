// Tests of the pipeline: normal run, resume from a checkpoint, retries, failure and cancellation.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ApiDataBridge.Checkpoints;
using ApiDataBridge.Engine;
using ApiDataBridge.Model;
using ApiDataBridge.Tests.Support;
using Xunit;

namespace ApiDataBridge.Tests
{

    public sealed class PipelineTests
    {

        private static PipelineOptions GetOptions(int MaxRetries)
        {

            return new PipelineOptions
            {

                Name="test",
                MaxRetries=MaxRetries,
                JitterRatio=0.0,

            };

        }// Options with no jitter, so that delays are predictable.

        private static Pipeline<int> GetPipeline(ScriptedSource Source, RecordingSink Sink, MemoryCheckpointStore Store, int MaxRetries, List<TimeSpan> Delays)
        {

            return new Pipeline<int>(Source, Sink, Store, GetOptions(MaxRetries), (Delay, Token)=>
            {

                Delays.Add(Delay);

                return Task.CompletedTask;

            });

        }// Builds a pipeline whose waiting time is recorded instead of really waited.

        [Fact]
        public async Task RunWritesEveryBatchAndStoresTheLastCheckpoint()
        {

            ScriptedSource Source=new ScriptedSource(3, 2);
            RecordingSink Sink=new RecordingSink();
            MemoryCheckpointStore Store=new MemoryCheckpointStore();
            Pipeline<int> Pipe=GetPipeline(Source, Sink, Store, 3, new List<TimeSpan>());

            PipelineResult Result=await Pipe.RunAsync(null, TestContext.Current.CancellationToken);

            Assert.Equal(PipelineStatus.Completed, Result.Status);
            Assert.Equal(3, Result.BatchesWritten);
            Assert.Equal(6, Result.ItemsWritten);
            Assert.Equal(new List<int> { 0, 1, 2, 3, 4, 5 }, Sink.WrittenItems);
            Assert.Equal("3", await Store.GetResumeTokenAsync("test", TestContext.Current.CancellationToken));

        }// Three batches of two items, then the checkpoint points after the last batch.

        [Fact]
        public async Task RunResumesAfterTheStoredCheckpoint()
        {

            ScriptedSource Source=new ScriptedSource(4, 1);
            RecordingSink Sink=new RecordingSink();
            MemoryCheckpointStore Store=new MemoryCheckpointStore();

            await Store.SetResumeTokenAsync("test", "2", TestContext.Current.CancellationToken);

            Pipeline<int> Pipe=GetPipeline(Source, Sink, Store, 3, new List<TimeSpan>());

            PipelineResult Result=await Pipe.RunAsync(null, TestContext.Current.CancellationToken);

            Assert.Equal(PipelineStatus.Completed, Result.Status);
            Assert.Equal(new List<int> { 2, 3 }, Sink.WrittenItems);
            Assert.Equal("2", Source.ReceivedTokens[0]);

        }// Batches 0 and 1 are not read again.

        [Fact]
        public async Task RunRetriesAfterAFailureAndResumesFromTheLastCheckpoint()
        {

            ScriptedSource Source=new ScriptedSource(4, 1)
            {

                FailAtBatch=2,
                FailuresRemaining=1,

            };

            RecordingSink Sink=new RecordingSink();
            MemoryCheckpointStore Store=new MemoryCheckpointStore();
            List<TimeSpan> Delays=new List<TimeSpan>();
            Pipeline<int> Pipe=GetPipeline(Source, Sink, Store, 3, Delays);

            PipelineResult Result=await Pipe.RunAsync(null, TestContext.Current.CancellationToken);

            Assert.Equal(PipelineStatus.Completed, Result.Status);
            Assert.Equal(new List<int> { 0, 1, 2, 3 }, Sink.WrittenItems);
            Assert.Equal(new List<string?> { null, "2" }, Source.ReceivedTokens);
            Assert.Single(Delays);

        }// The second attempt starts at token 2, so no batch is duplicated.

        [Fact]
        public async Task RunFailsWhenRetriesAreExhausted()
        {

            ScriptedSource Source=new ScriptedSource(3, 1)
            {

                FailAtBatch=1,
                FailuresRemaining=100,

            };

            RecordingSink Sink=new RecordingSink();
            List<TimeSpan> Delays=new List<TimeSpan>();
            Pipeline<int> Pipe=GetPipeline(Source, Sink, new MemoryCheckpointStore(), 2, Delays);

            PipelineResult Result=await Pipe.RunAsync(null, TestContext.Current.CancellationToken);

            Assert.Equal(PipelineStatus.Failed, Result.Status);
            Assert.IsType<InvalidOperationException>(Result.Error);
            Assert.Equal(1, Result.BatchesWritten);
            Assert.Equal(2, Delays.Count);

        }// Two retries are allowed, the third failure ends the run; the batch written before stays written.

        [Fact]
        public async Task RunDoesNotRetryANonRetryableError()
        {

            ScriptedSource Source=new ScriptedSource(3, 1)
            {

                FailAtBatch=0,
                FailuresRemaining=1,
                FailureToThrow=new ArgumentException("bad argument"),

            };

            List<TimeSpan> Delays=new List<TimeSpan>();
            Pipeline<int> Pipe=GetPipeline(Source, new RecordingSink(), new MemoryCheckpointStore(), 5, Delays);

            PipelineResult Result=await Pipe.RunAsync(null, TestContext.Current.CancellationToken);

            Assert.Equal(PipelineStatus.Failed, Result.Status);
            Assert.Empty(Delays);

        }// An argument error is a bug, not a transient problem.

        [Fact]
        public async Task RunReportsCancellationInsteadOfThrowing()
        {

            using CancellationTokenSource Cancellation=CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

            ScriptedSource Source=new ScriptedSource(5, 1);
            RecordingSink Sink=new RecordingSink
            {

                AfterBatch=(Count)=>
                {

                    if(Count==2)
                        Cancellation.Cancel();

                },

            };

            MemoryCheckpointStore Store=new MemoryCheckpointStore();
            Pipeline<int> Pipe=GetPipeline(Source, Sink, Store, 3, new List<TimeSpan>());

            PipelineResult Result=await Pipe.RunAsync(null, Cancellation.Token);

            Assert.Equal(PipelineStatus.Cancelled, Result.Status);
            Assert.Equal(2, Sink.BatchesWritten);

        }// The run stops after the second batch and says so.

        [Fact]
        public async Task RunReportsProgressAfterEachBatch()
        {

            List<PipelineProgress> Reports=new List<PipelineProgress>();
            Pipeline<int> Pipe=GetPipeline(new ScriptedSource(2, 3), new RecordingSink(), new MemoryCheckpointStore(), 1, new List<TimeSpan>());

            await Pipe.RunAsync(new Progress<PipelineProgress>(Report=>Reports.Add(Report)), TestContext.Current.CancellationToken);

            // Progress<T> posts to the captured context; give it a moment to deliver.
            await Task.Delay(100, TestContext.Current.CancellationToken);

            Assert.Equal(2, Reports.Count);
            Assert.Equal(6, Reports[1].ItemsWritten);

        }// One report per written batch.

    }

}
