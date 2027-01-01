// Tests of the view models of the main window.
using System;
using System.Collections.Generic;
using System.IO;
using LolTeam.Client.Services;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.ViewModels;
using LolTeam.Contracts.Enums;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class ViewModelTests
    {

        private readonly Localizer Localizer=new Localizer();
        private readonly NavigationService Navigation=new NavigationService();
        private readonly FakeSettingsStore Store=new FakeSettingsStore();
        private readonly FakeServerClient Server=new FakeServerClient();
        private readonly FakeCollectionService Collection=new FakeCollectionService();

        private MainWindowViewModel GetWindow()
        {

            return new MainWindowViewModel(Navigation, Localizer, new SettingsViewModel(Store, Localizer), new TeamSettingsViewModel(Server, Store, Localizer), GetDatabase(Navigation, Localizer), GetGlobalStats(Navigation, Localizer), GetDetailedStats(Navigation, Localizer), Collection, Server);

        }// A window wired to the fakes.

        private static DatabaseViewModel GetDatabase(NavigationService Navigation, Localizer Localizer)
        {

            return new DatabaseViewModel(new FakeStatsSource(), ()=>new Dictionary<string, string>(), new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc), Navigation, Localizer, TimeZoneInfo.Utc);

        }// A database screen on an empty fake source.

        private static GlobalStatsViewModel GetGlobalStats(NavigationService Navigation, Localizer Localizer)
        {

            return new GlobalStatsViewModel(new FakeStatsSource(), ()=>new Dictionary<string, string>(), new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc), Navigation, Localizer);

        }// A statistics screen on an empty fake source.

        private static DetailedStatsViewModel GetDetailedStats(NavigationService Navigation, Localizer Localizer)
        {

            return new DetailedStatsViewModel(new FakeStatsSource(), ()=>new Dictionary<string, string>(), new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc), Navigation, Localizer, TimeZoneInfo.Utc);

        }// A detailed statistics screen on an empty fake source.

        [Fact]
        public void DatabaseEntryShowsTheDatabaseScreen()
        {

            MainWindowViewModel Window=GetWindow();

            Window.Menu.Items[2].OpenCommand.Execute(null);

            Assert.IsType<DatabaseViewModel>(Window.Content);

        }// The menu entry "Consultation de la base" opens the real screen, not the placeholder.

        [Fact]
        public void DetailedStatsEntryShowsTheDetailedScreen()
        {

            MainWindowViewModel Window=GetWindow();

            Window.Menu.Items[4].OpenCommand.Execute(null);

            Assert.IsType<DetailedStatsViewModel>(Window.Content);

        }// The fifth entry is the detailed statistics screen.

        [Fact]
        public void GlobalStatsEntryShowsTheStatisticsScreen()
        {

            MainWindowViewModel Window=GetWindow();

            Window.Menu.Items[3].OpenCommand.Execute(null);

            Assert.IsType<GlobalStatsViewModel>(Window.Content);

        }// The fourth entry is no longer a placeholder.

        [Fact]
        public void WindowStartsOnSettingsWithMenuClosed()
        {

            MainWindowViewModel Window=GetWindow();

            Assert.IsType<SettingsViewModel>(Window.Content);
            Assert.False(Window.IsMenuOpen);

        }// First screen.

        [Fact]
        public void MenuButtonOpensAndClosesTheMenu()
        {

            MainWindowViewModel Window=GetWindow();

            Window.Header.ToggleMenuCommand.Execute(null);
            Assert.True(Window.IsMenuOpen);

            Window.Header.ToggleMenuCommand.Execute(null);
            Assert.False(Window.IsMenuOpen);

        }// A toggle.

        [Fact]
        public void ChoosingAMenuEntryShowsItsScreenAndClosesTheMenu()
        {

            MainWindowViewModel Window=GetWindow();

            Window.Header.ToggleMenuCommand.Execute(null);
            Window.Menu.Items[5].OpenCommand.Execute(null);

            PlaceholderViewModel Placeholder=Assert.IsType<PlaceholderViewModel>(Window.Content);

            Assert.Equal(ScreenId.Contact, Placeholder.Screen);
            Assert.Equal("Contact", Placeholder.Title);
            Assert.Equal("Bientôt disponible", Placeholder.Message);
            Assert.False(Window.IsMenuOpen);

        }// The last entry (contact) is still a placeholder: a screen without view model shows the "coming soon" text.

        [Fact]
        public void SettingsButtonComesBackToSettingsAndKeepsTheSameViewModel()
        {

            MainWindowViewModel Window=GetWindow();
            object First=Window.Content;

            Window.Menu.Items[5].OpenCommand.Execute(null);
            Window.Header.OpenSettingsCommand.Execute(null);

            Assert.Same(First, Window.Content);

        }// Unsaved text in the settings is not lost by a detour.

        [Fact]
        public void EveryMenuEntryOpensItsOwnScreen()
        {

            MainWindowViewModel Window=GetWindow();
            List<ScreenId> Opened=new List<ScreenId>();

            for(int Index=0; Index<Window.Menu.Items.Count; Index++)
            {

                Window.Menu.Items[Index].OpenCommand.Execute(null);
                Opened.Add(Navigation.Current);

            }

            Assert.Equal(new List<ScreenId> { ScreenId.Settings, ScreenId.TeamSettings, ScreenId.Database, ScreenId.GlobalStats, ScreenId.DetailedStats, ScreenId.Contact }, Opened);

        }// The six entries.

        [Fact]
        public void TeamEntryShowsTheTeamScreen()
        {

            MainWindowViewModel Window=GetWindow();

            Window.Menu.Items[1].OpenCommand.Execute(null);

            Assert.IsType<TeamSettingsViewModel>(Window.Content);

        }// Entry 1 is the team screen.

        [Fact]
        public void LanguageChangeRefreshesMenuAndHeaderTexts()
        {

            MainWindowViewModel Window=GetWindow();
            List<string> Changed=new List<string>();

            Window.Menu.Items[0].PropertyChanged+=(Sender, Arguments)=>Changed.Add(Arguments.PropertyName??string.Empty);
            Window.Header.PropertyChanged+=(Sender, Arguments)=>Changed.Add(Arguments.PropertyName??string.Empty);
            Localizer.SetLanguage("en");

            Assert.Contains("Title", Changed);
            Assert.Contains("MenuText", Changed);
            Assert.Equal("Settings", Window.Menu.Items[0].Title);
            Assert.Equal("Menu", Window.Header.MenuText);

        }// The screen reads the texts again.

        [Fact]
        public void HeaderShowsNameVersionAndUpdateDot()
        {

            HeaderViewModel Header=GetWindow().Header;

            Assert.Equal("Team of Legends", Header.AppName);
            Assert.StartsWith("v", Header.Version, StringComparison.Ordinal);
            Assert.False(Header.IsUpdateAvailable);

            Header.IsUpdateAvailable=true;

            Assert.True(Header.IsUpdateAvailable);

        }// The dot is off until an update is found.

        [Fact]
        public void SettingsScreenStartsFromSavedSettingsAndAppliesTheLanguage()
        {

            Store.Current=new AppSettings { DatabasePath="x.db", Language="en", Region=PlatformRoute.Na1, CollectedQueueKinds=new List<QueueKind> { QueueKind.Clash } };

            SettingsViewModel Settings=new SettingsViewModel(Store, Localizer);

            Assert.Equal("en", Localizer.Language);
            Assert.Equal("x.db", Settings.DatabasePath);
            Assert.Equal(PlatformRoute.Na1, Settings.Region);
            Assert.Equal(4, Settings.Queues.Count);
            Assert.False(Settings.Queues[0].IsSelected);
            Assert.True(Settings.Queues[2].IsSelected);
            Assert.Equal("Clash", Settings.Queues[2].Label);

        }// Queue 2 of the list is Clash.

        [Fact]
        public void ChangingTheLanguageAppliesAtOnceWithoutSaving()
        {

            SettingsViewModel Settings=new SettingsViewModel(Store, Localizer);

            Settings.Language="en";

            Assert.Equal("en", Localizer.Language);
            Assert.Equal("Save", Settings.SaveLabel);
            Assert.Equal(0, Store.SaveCount);

        }// Preview first, save later.

        [Fact]
        public void SavingStoresTheChosenValues()
        {

            SettingsViewModel Settings=new SettingsViewModel(Store, Localizer);

            Settings.DatabasePath="  E:/lol.db  ";
            Settings.Region=PlatformRoute.Kr;
            Settings.Language="en";
            Settings.Queues[1].IsSelected=false;
            Settings.Queues[3].IsSelected=true;
            Settings.SaveCommand.Execute(null);

            Assert.Equal(1, Store.SaveCount);
            Assert.Equal("E:/lol.db", Store.Current.DatabasePath);
            Assert.Equal(PlatformRoute.Kr, Store.Current.Region);
            Assert.Equal("en", Store.Current.Language);
            Assert.Equal(new List<QueueKind> { QueueKind.SoloQueue, QueueKind.Tournament }, Store.Current.CollectedQueueKinds);
            Assert.Equal("Settings saved.", Settings.Status);

        }// Path is trimmed, queues are read from the check boxes.

        [Fact]
        public void EmptyDatabasePathIsRefusedAndNothingIsSaved()
        {

            SettingsViewModel Settings=new SettingsViewModel(Store, Localizer);

            Settings.DatabasePath="   ";
            Settings.SaveCommand.Execute(null);

            Assert.Equal(0, Store.SaveCount);
            Assert.Equal("L'emplacement de la base ne peut pas être vide.", Settings.Status);

        }// The message is in the current language.

        [Fact]
        public void SaveFailureIsShownToTheUser()
        {

            SettingsViewModel Settings=new SettingsViewModel(Store, Localizer);

            Store.FailureToThrow=new IOException("disk full");
            Settings.SaveCommand.Execute(null);

            Assert.Equal("Échec de l'enregistrement : disk full", Settings.Status);

            Store.FailureToThrow=new UnauthorizedAccessException("denied");
            Settings.SaveCommand.Execute(null);

            Assert.Contains("denied", Settings.Status, StringComparison.Ordinal);

        }// Both kinds of file errors are handled.

        [Fact]
        public void AppServicesAreAssembledWithoutTouchingTheRealFolders()
        {

            using TemporaryFolder Folder=new TemporaryFolder();

            AppServices Services=AppServices.Create(Folder.GetFile("settings.json"), Folder.GetFile("data.db"));

            Assert.IsType<SettingsViewModel>(Services.MainWindow.Content);
            Assert.Equal(Folder.GetFile("data.db"), Assert.IsType<SettingsViewModel>(Services.MainWindow.Content).DatabasePath);
            Assert.False(File.Exists(Folder.GetFile("settings.json")));

        }// Nothing is written until the user saves.

    }

}
