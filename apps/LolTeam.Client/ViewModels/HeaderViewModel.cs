// Persistent header: name, version, update dot, and the Settings and Menu buttons.
using System;
using System.Threading;
using System.Windows.Input;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Collection;
using LolTeam.Client.Services.Server;

namespace LolTeam.Client.ViewModels
{

    public sealed class HeaderViewModel : ViewModelBase
    {

        private readonly ILocalizer Localizer;
        private readonly ICollectionService Collection;
        private readonly IServerClient Server;
        private readonly AsyncRelayCommand Refresh;
        private readonly SynchronizationContext? Context;
        private bool UpdateAvailable;

        public HeaderViewModel(ILocalizer Localizer, INavigationService Navigation, Action ToggleMenuAction, ICollectionService Collection, IServerClient Server)
        {

            this.Localizer=Localizer;
            this.Collection=Collection;
            this.Server=Server;

            // The collection reports from a background thread: its messages are brought back to the thread that built this view model (the screen thread).
            Context=SynchronizationContext.Current;
            Refresh=new AsyncRelayCommand(async CancelToken=>await Collection.RunAsync(CancelToken), ()=>Server.IsSignedIn);
            Collection.StatusChanged+=(Sender, Arguments)=>SetStatusRefreshed();

            OpenSettingsCommand=new RelayCommand(()=>Navigation.SetCurrent(ScreenId.Settings));
            ToggleMenuCommand=new RelayCommand(ToggleMenuAction);
            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();

        }// Builds the commands and follows language changes.

        public ICommand OpenSettingsCommand { get; }

        public ICommand ToggleMenuCommand { get; }

        public ICommand RefreshCommand
        {

            get
            {

                return Refresh;

            }

        }// Starts a collection now (available when signed in and not already collecting).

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

        public string RefreshText
        {

            get
            {

                return Localizer.GetText("Header.Refresh");

            }

        }// Label of the Refresh button.

        public string CollectionText
        {

            get
            {

                CollectionStatus Status=Collection.Status;

                switch(Status.State)
                {

                    case CollectionState.Running:
                        return Localizer.GetText("Collection.Running", Status.NewMatches);

                    case CollectionState.Completed:
                        return Localizer.GetText("Collection.Completed", Status.NewMatches);

                    case CollectionState.Failed:
                        return Localizer.GetText("Collection.Failed", Status.Detail??string.Empty);

                    case CollectionState.Cancelled:
                        return Localizer.GetText("Collection.Cancelled");

                    case CollectionState.NotSignedIn:
                        return Localizer.GetText("Collection.NotSignedIn");

                    case CollectionState.NoTeam:
                        return Localizer.GetText("Collection.NoTeam");

                    default:
                        return string.Empty;

                }

            }

        }// What the collection is doing, in the current language (empty when idle).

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
            RaisePropertyChanged(nameof(RefreshText));
            RaisePropertyChanged(nameof(CollectionText));

        }// Refreshes every text after a language change.

        public void SetRefreshStateRefreshed()
        {

            Refresh.RaiseCanExecuteChanged();

        }// Asks the screen to read again whether Refresh is available (after a sign-in or sign-out).

        private void SetStatusRefreshed()
        {

            if(Context is null)
                SetCollectionTextRefreshed();
            else
                Context.Post(State=>SetCollectionTextRefreshed(), null);

        }// Brings a status change back to the screen thread.

        private void SetCollectionTextRefreshed()
        {

            RaisePropertyChanged(nameof(CollectionText));
            Refresh.RaiseCanExecuteChanged();

        }// Shows the new status and re-evaluates the Refresh button.

    }

}
