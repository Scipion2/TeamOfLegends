// Final state of a pipeline run.
using System;

namespace ApiDataBridge.Model
{

    public enum PipelineStatus
    {

        // Every batch was read and written.
        Completed,

        // The caller stopped the run before the end.
        Cancelled,

        // An error could not be recovered.
        Failed,

    }

}
