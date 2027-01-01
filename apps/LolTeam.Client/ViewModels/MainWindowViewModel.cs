// View model of the main window: header, side menu, and the screen shown in the content area.
using System;
using System.Collections.Generic;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Collection;
using LolTeam.Client.Services.Server;

namespace LolTeam.Client.ViewModels
{

    public sealed class MainWindowViewModel : ViewModelBase
    {

        private readonly INavigationService Navigation;
        private readonly ILocalizer Localizer;
        private readonly SettingsViewModel Settings;
        private readonly TeamSettingsViewModel TeamSettings;
        private readonly DatabaseViewModel Database;
        private readonly GlobalStatsViewModel GlobalStats;
        private readonly DetailedStatsViewModel DetailedStats;
        private readonly Dictionary<ScreenId, PlaceholderViewModel> Placeholders=new Dictionary<ScreenId, PlaceholderViewModel>();
        private bool MenuOpen;
        private object CurrentContent;

        public MainWindowViewModel(INavigationService Navigation, ILocalizer Localizer, SettingsViewModel Settings, TeamSettingsViewModel TeamSettings, DatabaseViewModel Database, GlobalStatsViewModel GlobalStats, DetailedStatsViewModel DetailedStats, ICollectionService Collection, IServerClient Server)
        {

            this.Navigation=Navigation;
            this.Localizer=Localizer;
            this.Settings=Settings;
            this.TeamSettings=TeamSettings;
            this.Database=Database;
            this.GlobalStats=GlobalStats;
            this.DetailedStats=DetailedStats;

            Header=new HeaderViewModel(Localizer, Navigation, ()=>IsMenuOpen=!IsMenuOpen, Collection, Server);
            Menu=new MenuViewModel(Navigation, Localizer);
            CurrentContent=GetContent(Navigation.Current);
            Navigation.CurrentChanged+=(Sender, Arguments)=>SetContentRefreshed();
            TeamSettings.SignedInChanged+=(Sender, Arguments)=>Header.SetRefreshStateRefreshed();

        }// Builds the parts and follows navigation.

        public HeaderViewModel Header { get; }

        public MenuViewModel Menu { get; }

        public bool IsMenuOpen
        {

            get
            {

                return MenuOpen;

            }

            set
            {

                SetField(ref MenuOpen, value);

            }

        }// True when the side menu is visible.

        public object Content
        {

            get
            {

                return CurrentContent;

            }

        }// View model of the screen shown; the window picks the matching view.

        private object GetContent(ScreenId Screen)
        {

            if(Screen==ScreenId.Settings)
                return Settings;

            if(Screen==ScreenId.TeamSettings)
                return TeamSettings;

            if(Screen==ScreenId.Database)
                return Database;

            if(Screen==ScreenId.GlobalStats)
                return GlobalStats;

            if(Screen==ScreenId.DetailedStats)
                return DetailedStats;

            if(!Placeholders.TryGetValue(Screen, out PlaceholderViewModel? Placeholder))
            {

                Placeholder=new PlaceholderViewModel(Screen, "Menu."+Screen, Localizer);
                Placeholders[Screen]=Placeholder;

            }

            return Placeholder;

        }// The view model of a screen, created once.

        private void SetContentRefreshed()
        {

            CurrentContent=GetContent(Navigation.Current);
            RaisePropertyChanged(nameof(Content));
            IsMenuOpen=false;

        }// Shows the chosen screen and closes the menu.

    }

}
