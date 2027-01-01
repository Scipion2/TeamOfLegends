// A folder that exists for the duration of a test and is deleted afterwards.
using System;
using System.IO;

namespace LolTeam.Client.Tests.Support
{

    internal sealed class TemporaryFolder : IDisposable
    {

        public TemporaryFolder()
        {

            Path=System.IO.Path.Combine(System.IO.Path.GetTempPath(), "tol-tests-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);

        }// Creates the folder.

        public string Path { get; }

        public string GetFile(string Name)
        {

            return System.IO.Path.Combine(Path, Name);

        }// Path of a file inside the folder.

        public void Dispose()
        {

            if(Directory.Exists(Path))
                Directory.Delete(Path, true);

        }// Deletes the folder and its content.

    }

}
