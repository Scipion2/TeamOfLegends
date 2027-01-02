// Assembly of the services by hand (no injection container): who creates what is visible in one place.
using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Auth;
using ApiConnector.Http;
using ApiConnector.Model;
using ApiConnector.RateLimit;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Champions;
using LolTeam.Client.Services.Collection;
using LolTeam.Client.Services.Pdf;
using LolTeam.Client.Services.Server;
using LolTeam.Client.Services.Stats;
using LolTeam.Client.Services.Updates;
using LolTeam.Client.ViewModels;
using LolTeam.Core.Games;

namespace LolTeam.Client
{

    public sealed class AppServices : IDisposable
    {

        private readonly HttpClient Http;
        private readonly IUpdateChecker UpdateChecker;

        private AppServices(ILocalizer Localizer, INavigationService Navigation, ISettingsStore SettingsStore, MainWindowViewModel MainWindow, CollectionScheduler Scheduler, HttpClient Http, IUpdateChecker UpdateChecker)
        {

            this.Localizer=Localizer;
            this.Navigation=Navigation;
            this.SettingsStore=SettingsStore;
            this.MainWindow=MainWindow;
            this.Scheduler=Scheduler;
            this.Http=Http;
            this.UpdateChecker=UpdateChecker;

        }// Keeps the created parts.

        public ILocalizer Localizer { get; }

        public INavigationService Navigation { get; }

        public ISettingsStore SettingsStore { get; }

        public MainWindowViewModel MainWindow { get; }

        public CollectionScheduler Scheduler { get; }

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
            HttpClient Http=new HttpClient();
            ServerClient Server=new ServerClient(Http, ()=>SettingsStore.GetSettings().ServerAddress, new ServerSession());
            CollectionService Collection=new CollectionService(SettingsStore, Server, QueueCatalog.GetEmbedded(), TimeProvider.System);
            CollectionScheduler Scheduler=new CollectionScheduler(Collection, TimeProvider.System);
            SettingsViewModel Settings=new SettingsViewModel(SettingsStore, Localizer);
            TeamSettingsViewModel TeamSettings=new TeamSettingsViewModel(Server, SettingsStore, Localizer);
            ChampionNames ChampionNameSource=new ChampionNames(Localizer);
            StatsFilterViewModel StatsFilter=new StatsFilterViewModel(Localizer, null, ChampionNameSource);
            StatsPdfExport PdfExport=new StatsPdfExport(new SkiaPdfExporter(), Localizer, StatsFilter, TeamSettings.GetTeamName, TimeProvider.System, TimeZoneInfo.Local);
            DatabaseViewModel Database=new DatabaseViewModel(new SqliteStatsSource(SettingsStore), TeamSettings.GetMemberNames, StatsFilter, Navigation, Localizer, null, ChampionNameSource);
            GlobalStatsViewModel GlobalStats=new GlobalStatsViewModel(new SqliteStatsSource(SettingsStore), TeamSettings.GetMemberNames, StatsFilter, Navigation, Localizer, PdfExport);
            DetailedStatsViewModel DetailedStats=new DetailedStatsViewModel(new SqliteStatsSource(SettingsStore), TeamSettings.GetMemberNames, StatsFilter, Navigation, Localizer, null, PdfExport, ChampionNameSource);
            MainWindowViewModel MainWindow=new MainWindowViewModel(Navigation, Localizer, Settings, TeamSettings, Database, GlobalStats, DetailedStats, Collection, Server);

            // The automatic collection runs only while the user is signed in.
            TeamSettings.SignedInChanged+=(Sender, Arguments)=>
            {

                if(TeamSettings.IsSignedIn)
                    Scheduler.SetStarted();
                else
                    Scheduler.SetStopped();

            };

            ApiClient GitHub=new ApiClient(
                Http,
                new ApiClientOptions { BaseAddress=new Uri("https://api.github.com/"), UserAgent="TeamOfLegends/"+AppInfo.GetVersion(), MaxRetries=1 },
                new NoAuthenticator(),
                new NoRateLimiter());

            return new AppServices(Localizer, Navigation, SettingsStore, MainWindow, Scheduler, Http, new UpdateChecker(GitHub, AppInfo.GetVersion()));

        }// Assembly with chosen paths (the tests use temporary ones).

        public async Task RunStartupAsync(CancellationToken CancelToken)
        {

            MainWindow.Header.IsUpdateAvailable=await UpdateChecker.GetIsUpdateAvailableAsync(CancelToken);

        }// Work done once the window is open: the update check (it never blocks the window from showing).

        public void Dispose()
        {

            Scheduler.Dispose();
            Http.Dispose();

        }// Stops the automatic collection and releases the network client.

    }

}
