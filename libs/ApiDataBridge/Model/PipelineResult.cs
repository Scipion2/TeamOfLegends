// Outcome of a pipeline run. A run never throws because of its source or its sink: the error is reported here.
using System;

namespace ApiDataBridge.Model
{

    public sealed record PipelineResult(PipelineStatus Status, int BatchesWritten, long ItemsWritten, string? LastResumeToken, Exception? Error);

}
