// Tests of the settings file.
using System;
using System.Collections.Generic;
using System.IO;
using LolTeam.Client.Services;
using LolTeam.Client.Tests.Support;
using LolTeam.Contracts.Enums;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class SettingsStoreTests
    {

        [Fact]
        public void MissingFileGivesDefaults()
        {

            using TemporaryFolder Folder=new TemporaryFolder();
            JsonSettingsStore Store=new JsonSettingsStore(Folder.GetFile("settings.json"), "base.db");

            AppSettings Settings=Store.GetSettings();

            Assert.Equal("base.db", Settings.DatabasePath);
            Assert.Equal("fr", Settings.Language);
            Assert.Equal(PlatformRoute.Euw1, Settings.Region);
            Assert.Equal(new List<QueueKind> { QueueKind.SoloQueue, QueueKind.Flex }, Settings.CollectedQueueKinds);

        }// First launch.

        [Fact]
        public void SettingsSurviveASaveAndALoad()
        {

            using TemporaryFolder Folder=new TemporaryFolder();
            JsonSettingsStore Store=new JsonSettingsStore(Folder.GetFile("sub/settings.json"), "base.db");
            AppSettings Saved=new AppSettings { DatabasePath="D:/data.db", Language="en", Region=PlatformRoute.Kr, CollectedQueueKinds=new List<QueueKind> { QueueKind.Clash, QueueKind.Tournament } };

            Store.SetSettings(Saved);

            AppSettings Loaded=new JsonSettingsStore(Folder.GetFile("sub/settings.json"), "base.db").GetSettings();

            Assert.Equal("D:/data.db", Loaded.DatabasePath);
            Assert.Equal("en", Loaded.Language);
            Assert.Equal(PlatformRoute.Kr, Loaded.Region);
            Assert.Equal(new List<QueueKind> { QueueKind.Clash, QueueKind.Tournament }, Loaded.CollectedQueueKinds);

        }// The folder is created, enums are kept.

        [Fact]
        public void SavingLeavesNoTemporaryFile()
        {

            using TemporaryFolder Folder=new TemporaryFolder();
            JsonSettingsStore Store=new JsonSettingsStore(Folder.GetFile("settings.json"), "base.db");

            Store.SetSettings(new AppSettings { DatabasePath="a.db" });
            Store.SetSettings(new AppSettings { DatabasePath="b.db" });

            Assert.Equal("b.db", Store.GetSettings().DatabasePath);
            Assert.False(File.Exists(Folder.GetFile("settings.json.tmp")));

        }// The second save replaces the first.

        [Fact]
        public void DamagedFileGivesDefaultsInsteadOfCrashing()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            File.WriteAllText(Folder.GetFile("settings.json"), "{ not json");

            Assert.Equal("base.db", new JsonSettingsStore(Folder.GetFile("settings.json"), "base.db").GetSettings().DatabasePath);

        }// The application must start anyway.

        [Fact]
        public void EmptyDatabasePathInTheFileIsReplacedByTheDefault()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            File.WriteAllText(Folder.GetFile("settings.json"), "{ \"Language\": \"en\" }");

            AppSettings Settings=new JsonSettingsStore(Folder.GetFile("settings.json"), "base.db").GetSettings();

            Assert.Equal("base.db", Settings.DatabasePath);
            Assert.Equal("en", Settings.Language);

        }// A partial file keeps what it says and fills the rest.

    }

}
