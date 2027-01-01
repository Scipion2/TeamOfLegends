// Test source: yields numbered batches, resumes after a numeric token, and can fail on demand.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using ApiDataBridge.Abstractions;
using ApiDataBridge.Model;

namespace ApiDataBridge.Tests.Support
{

    internal sealed class ScriptedSource : IDataSource<int>
    {

        private readonly int BatchCount;
        private readonly int BatchSize;

        // Batch index at which the source throws while FailuresRemaining is above zero.
        public int FailAtBatch { get; set; }=-1;
        public int FailuresRemaining { get; set; }
        public Exception FailureToThrow { get; set; }=new InvalidOperationException("Scripted failure.");

        // Resume token received by each call, in order.
        public List<string?> ReceivedTokens { get; }=new List<string?>();

        public ScriptedSource(int BatchCount, int BatchSize)
        {

            this.BatchCount=BatchCount;
            this.BatchSize=BatchSize;

        }// Stores the shape of the data to produce.

        public async IAsyncEnumerable<DataBatch<int>> GetBatchesAsync(string? ResumeToken, [EnumeratorCancellation] CancellationToken CancelToken)
        {

            ReceivedTokens.Add(ResumeToken);

            int FirstIndex=ResumeToken is null ? 0 : int.Parse(ResumeToken, CultureInfo.InvariantCulture);

            for(int Index=FirstIndex; Index<BatchCount; Index++)
            {

                CancelToken.ThrowIfCancellationRequested();

                if(FailuresRemaining>0 && Index==FailAtBatch)
                {

                    FailuresRemaining--;

                    throw FailureToThrow;

                }

                await Task.Yield();

                List<int> Items=new List<int>();

                for(int Offset=0; Offset<BatchSize; Offset++)
                    Items.Add((Index*BatchSize)+Offset);

                yield return new DataBatch<int>(Items, (Index+1).ToString(CultureInfo.InvariantCulture));

            }

        }// Produces the batches that follow the token.

    }

}
