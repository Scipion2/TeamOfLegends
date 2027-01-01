// Assembly of the services by hand (no injection container): who creates what is visible in one place.
using System;
using System.IO;
using LolTeam.Client.Services;
using LolTeam.Client.ViewModels;

namespace LolTeam.Client
{

    public sealed class AppServices
    {

        private AppServices(ILocalizer Localizer, INavigationService Navigation, ISettingsStore SettingsStore, MainWindowViewModel MainWindow)
        {

            this.Localizer=Localizer;
            this.Navigation=Navigation;
            this.SettingsStore=SettingsStore;
            this.MainWindow=MainWindow;

        }// Keeps the created parts.

        public ILocalizer Localizer { get; }

        public INavigationService Navigation { get; }

        public ISettingsStore SettingsStore { get; }

        public MainWindowViewModel MainWindow { get; }

        public static AppServices Create()
        {

            string Folder=JsonSettingsStore.GetDefaultFolder();

            return Create(Path.Combine(Folder, "settings.json"), Path.Combine(Folder, "teamoflegends.db"));

        }// Assembly with the real folders of the user.

        public static AppServices Create(string SettingsFilePath, string DefaultDatabasePath)
        {

            Localizer Localizer=new Localizer();
            NavigationService Navigation=new NavigationService();
            JsonSettingsStore SettingsStore=new JsonSettingsStore(SettingsFilePath, DefaultDatabasePath);
            SettingsViewModel Settings=new SettingsViewModel(SettingsStore, Localizer);
            MainWindowViewModel MainWindow=new MainWindowViewModel(Navigation, Localizer, Settings);

            return new AppServices(Localizer, Navigation, SettingsStore, MainWindow);

        }// Assembly with chosen paths (the tests use temporary ones).

    }

}
