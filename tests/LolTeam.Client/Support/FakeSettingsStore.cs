// Settings store that keeps the settings in memory and counts the saves.
using System;
using LolTeam.Client.Services;

namespace LolTeam.Client.Tests.Support
{

    internal sealed class FakeSettingsStore : ISettingsStore
    {

        public AppSettings Current { get; set; }=new AppSettings { DatabasePath="default.db" };

        public int SaveCount { get; private set; }

        public Exception? FailureToThrow { get; set; }

        public AppSettings GetSettings()
        {

            return Current;

        }// The settings held in memory.

        public void SetSettings(AppSettings Settings)
        {

            if(FailureToThrow is not null)
                throw FailureToThrow;

            Current=Settings;
            SaveCount++;

        }// Keeps the settings, or fails on demand.

    }

}
