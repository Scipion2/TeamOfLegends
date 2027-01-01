// Tests of the JSON file checkpoint store.
using System;
using System.IO;
using System.Threading.Tasks;
using ApiDataBridge.Checkpoints;
using Xunit;

namespace ApiDataBridge.Tests
{

    public sealed class FileCheckpointStoreTests : IDisposable
    {

        private readonly string Folder;

        public FileCheckpointStoreTests()
        {

            Folder=Path.Combine(Path.GetTempPath(), "ApiDataBridgeTests-"+Guid.NewGuid().ToString("N"));

        }// Each test gets its own temporary folder.

        public void Dispose()
        {

            if(Directory.Exists(Folder))
                Directory.Delete(Folder, true);

        }// Removes the temporary folder.

        [Fact]
        public async Task MissingFileMeansNoToken()
        {

            using FileCheckpointStore Store=new FileCheckpointStore(Path.Combine(Folder, "checkpoints.json"));

            Assert.Null(await Store.GetResumeTokenAsync("a", TestContext.Current.CancellationToken));

        }// Nothing stored yet.

        [Fact]
        public async Task TokenSurvivesANewInstance()
        {

            string Path1=Path.Combine(Folder, "sub", "checkpoints.json");

            using FileCheckpointStore First=new FileCheckpointStore(Path1);

            await First.SetResumeTokenAsync("a", "42", TestContext.Current.CancellationToken);

            using FileCheckpointStore Second=new FileCheckpointStore(Path1);

            Assert.Equal("42", await Second.GetResumeTokenAsync("a", TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(Path1)!, "*.tmp"));

        }// The folder is created, the value is read back, no temporary file remains.

        [Fact]
        public async Task PipelinesAreStoredIndependentlyAndNullClearsOne()
        {

            using FileCheckpointStore Store=new FileCheckpointStore(Path.Combine(Folder, "checkpoints.json"));

            await Store.SetResumeTokenAsync("a", "1", TestContext.Current.CancellationToken);
            await Store.SetResumeTokenAsync("b", "2", TestContext.Current.CancellationToken);
            await Store.SetResumeTokenAsync("a", null, TestContext.Current.CancellationToken);

            Assert.Null(await Store.GetResumeTokenAsync("a", TestContext.Current.CancellationToken));
            Assert.Equal("2", await Store.GetResumeTokenAsync("b", TestContext.Current.CancellationToken));

        }// Clearing "a" keeps "b".

    }

}
