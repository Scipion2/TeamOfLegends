// One batch of items read from a source, with the token to store once the batch is written.
using System;
using System.Collections.Generic;

namespace ApiDataBridge.Model
{

    // NextResumeToken is null when the source cannot resume after this batch.
    public sealed record DataBatch<TItem>(IReadOnlyList<TItem> Items, string? NextResumeToken);

}
