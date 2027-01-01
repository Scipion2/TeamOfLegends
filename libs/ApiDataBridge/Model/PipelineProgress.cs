// Progress report sent after each written batch.
using System;

namespace ApiDataBridge.Model
{

    public sealed record PipelineProgress(int BatchesWritten, long ItemsWritten, string? LastResumeToken);

}
