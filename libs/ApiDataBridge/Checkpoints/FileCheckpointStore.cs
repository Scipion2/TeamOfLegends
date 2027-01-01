// Checkpoint store kept in one JSON file. Every write goes to a temporary file first, then replaces the real file, so a crash never leaves a half-written file.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ApiDataBridge.Abstractions;

namespace ApiDataBridge.Checkpoints
{

    public sealed class FileCheckpointStore : ICheckpointStore, IDisposable
    {

        private readonly string FilePath;
        private readonly SemaphoreSlim FileLock=new SemaphoreSlim(1, 1);

        public FileCheckpointStore(string FilePath)
        {

            if(string.IsNullOrWhiteSpace(FilePath))
                throw new ArgumentException("The file path is required.", nameof(FilePath));

            this.FilePath=FilePath;

        }// Stores the path of the JSON file (created on the first write).

        public void Dispose()
        {

            FileLock.Dispose();

        }// Releases the lock used to serialize file access.

        public async Task<string?> GetResumeTokenAsync(string PipelineName, CancellationToken CancelToken)
        {

            await FileLock.WaitAsync(CancelToken).ConfigureAwait(false);

            try
            {

                Dictionary<string, string> Tokens=await GetTokensAsync(CancelToken).ConfigureAwait(false);

                return Tokens.TryGetValue(PipelineName, out string? Found) ? Found : null;

            }
            finally
            {

                FileLock.Release();

            }

        }// Reads the file and returns the token of the pipeline, or null.

        public async Task SetResumeTokenAsync(string PipelineName, string? ResumeToken, CancellationToken CancelToken)
        {

            await FileLock.WaitAsync(CancelToken).ConfigureAwait(false);

            try
            {

                Dictionary<string, string> Tokens=await GetTokensAsync(CancelToken).ConfigureAwait(false);

                if(ResumeToken is null)
                    Tokens.Remove(PipelineName);
                else
                    Tokens[PipelineName]=ResumeToken;

                await SetTokensAsync(Tokens, CancelToken).ConfigureAwait(false);

            }
            finally
            {

                FileLock.Release();

            }

        }// Updates the token of the pipeline and rewrites the file atomically.

        private async Task<Dictionary<string, string>> GetTokensAsync(CancellationToken CancelToken)
        {

            if(!File.Exists(FilePath))
                return new Dictionary<string, string>();

            await using FileStream Input=new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);

            Dictionary<string, string>? Tokens=await JsonSerializer.DeserializeAsync<Dictionary<string, string>>(Input, cancellationToken: CancelToken).ConfigureAwait(false);

            return Tokens??new Dictionary<string, string>();

        }// Loads the whole file; a missing file means no token. A corrupt file throws JsonException (the caller decides what to do).

        private async Task SetTokensAsync(Dictionary<string, string> Tokens, CancellationToken CancelToken)
        {

            string? Directory=Path.GetDirectoryName(Path.GetFullPath(FilePath));

            if(!string.IsNullOrEmpty(Directory))
                System.IO.Directory.CreateDirectory(Directory);

            string TemporaryPath=FilePath+"."+Guid.NewGuid().ToString("N")+".tmp";

            try
            {

                await using(FileStream Output=new FileStream(TemporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {

                    await JsonSerializer.SerializeAsync(Output, Tokens, cancellationToken: CancelToken).ConfigureAwait(false);
                    await Output.FlushAsync(CancelToken).ConfigureAwait(false);

                }

                File.Move(TemporaryPath, FilePath, true);

            }
            finally
            {

                if(File.Exists(TemporaryPath))
                    File.Delete(TemporaryPath);

            }

        }// Writes to a temporary file, then replaces the real file in one step.

    }

}
