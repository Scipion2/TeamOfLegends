// Persistent header: name, version, update dot, and the Settings and Menu buttons.
using System;
using System.Windows.Input;
using LolTeam.Client.Services;

namespace LolTeam.Client.ViewModels
{

    public sealed class HeaderViewModel : ViewModelBase
    {

        private readonly ILocalizer Localizer;
        private bool UpdateAvailable;

        public HeaderViewModel(ILocalizer Localizer, INavigationService Navigation, Action ToggleMenuAction)
        {

            this.Localizer=Localizer;

            OpenSettingsCommand=new RelayCommand(()=>Navigation.SetCurrent(ScreenId.Settings));
            ToggleMenuCommand=new RelayCommand(ToggleMenuAction);
            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();

        }// Builds the commands and follows language changes.

        public ICommand OpenSettingsCommand { get; }

        public ICommand ToggleMenuCommand { get; }

        public string AppName
        {

            get
            {

                return AppInfo.Name;

            }

        }// Name of the application.

        public string Version
        {

            get
            {

                return "v"+AppInfo.GetVersion();

            }

        }// Version shown next to the name.

        public bool IsUpdateAvailable
        {

            get
            {

                return UpdateAvailable;

            }

            set
            {

                SetField(ref UpdateAvailable, value);

            }

        }// True when a newer version exists: the screen shows a coloured dot.

        public string SettingsText
        {

            get
            {

                return Localizer.GetText("Header.Settings");

            }

        }// Label of the Settings button.

        public string MenuText
        {

            get
            {

                return Localizer.GetText("Header.Menu");

            }

        }// Label of the Menu button.

        public string UpdateText
        {

            get
            {

                return Localizer.GetText("Header.UpdateAvailable");

            }

        }// Tooltip of the update dot.

        private void SetTextsRefreshed()
        {

            RaisePropertyChanged(nameof(SettingsText));
            RaisePropertyChanged(nameof(MenuText));
            RaisePropertyChanged(nameof(UpdateText));

        }// Refreshes every text after a language change.

    }

}
