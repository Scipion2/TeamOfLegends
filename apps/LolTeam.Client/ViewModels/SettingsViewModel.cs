// Settings screen: language, region, database location and queues to collect.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using LolTeam.Client.Services;
using LolTeam.Contracts.Enums;

namespace LolTeam.Client.ViewModels
{

    public sealed class SettingsViewModel : ViewModelBase
    {

        // Queues the user can choose from. "Other" is never collected.
        private static readonly QueueKind[] SelectableKinds={ QueueKind.SoloQueue, QueueKind.Flex, QueueKind.Clash, QueueKind.Tournament };

        private readonly ISettingsStore Store;
        private readonly ILocalizer Localizer;
        private string SelectedLanguageCode;
        private PlatformRoute SelectedRegion;
        private string DatabasePathText;
        private string StatusMessage=string.Empty;

        public SettingsViewModel(ISettingsStore Store, ILocalizer Localizer)
        {

            this.Store=Store;
            this.Localizer=Localizer;

            AppSettings Settings=Store.GetSettings();

            SelectedLanguageCode=Settings.Language;
            SelectedRegion=Settings.Region;
            DatabasePathText=Settings.DatabasePath;

            List<QueueOptionViewModel> Options=new List<QueueOptionViewModel>();

            for(int Index=0; Index<SelectableKinds.Length; Index++)
                Options.Add(new QueueOptionViewModel(SelectableKinds[Index], Settings.CollectedQueueKinds.Contains(SelectableKinds[Index]), Localizer));

            Queues=Options;
            SaveCommand=new RelayCommand(SetSettingsSaved);
            Localizer.SetLanguage(Settings.Language);
            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();

        }// Loads the saved settings and applies the saved language.

        public IReadOnlyList<QueueOptionViewModel> Queues { get; }

        public ICommand SaveCommand { get; }

        public IReadOnlyList<string> Languages
        {

            get
            {

                return Localizer.GetSupportedLanguages();

            }

        }// Codes of the available languages.

        public IReadOnlyList<PlatformRoute> Regions { get; }=Enum.GetValues<PlatformRoute>();

        public string Language
        {

            get
            {

                return SelectedLanguageCode;

            }

            set
            {

                if(SetField(ref SelectedLanguageCode, value))
                    Localizer.SetLanguage(value);

            }

        }// Chosen language; the interface changes at once, before saving.

        public PlatformRoute Region
        {

            get
            {

                return SelectedRegion;

            }

            set
            {

                SetField(ref SelectedRegion, value);

            }

        }// Chosen region.

        public string DatabasePath
        {

            get
            {

                return DatabasePathText;

            }

            set
            {

                SetField(ref DatabasePathText, value);

            }

        }// Location of the database file.

        public string Status
        {

            get
            {

                return StatusMessage;

            }

            private set
            {

                SetField(ref StatusMessage, value);

            }

        }// Result of the last save, for the user.

        public string Title
        {

            get
            {

                return Localizer.GetText("Settings.Title");

            }

        }// Title of the screen.

        public string LanguageLabel
        {

            get
            {

                return Localizer.GetText("Settings.Language");

            }

        }// Label of the language choice.

        public string RegionLabel
        {

            get
            {

                return Localizer.GetText("Settings.Region");

            }

        }// Label of the region choice.

        public string DatabasePathLabel
        {

            get
            {

                return Localizer.GetText("Settings.DatabasePath");

            }

        }// Label of the database location.

        public string QueuesLabel
        {

            get
            {

                return Localizer.GetText("Settings.Queues");

            }

        }// Label of the queue list.

        public string SaveLabel
        {

            get
            {

                return Localizer.GetText("Settings.Save");

            }

        }// Label of the save button.

        private void SetSettingsSaved()
        {

            if(string.IsNullOrWhiteSpace(DatabasePathText))
            {

                Status=Localizer.GetText("Settings.PathRequired");

                return;

            }

            List<QueueKind> Collected=new List<QueueKind>();

            for(int Index=0; Index<Queues.Count; Index++)
            {

                if(Queues[Index].IsSelected)
                    Collected.Add(Queues[Index].Kind);

            }

            try
            {

                Store.SetSettings(new AppSettings
                {

                    DatabasePath=DatabasePathText.Trim(),
                    Language=SelectedLanguageCode,
                    CollectedQueueKinds=Collected,
                    Region=SelectedRegion,

                });

                Status=Localizer.GetText("Settings.Saved");

            }
            catch(System.IO.IOException Failure)
            {

                Status=Localizer.GetText("Settings.SaveFailed", Failure.Message);

            }
            catch(UnauthorizedAccessException Failure)
            {

                Status=Localizer.GetText("Settings.SaveFailed", Failure.Message);

            }

        }// Checks and saves the settings; the result is shown in Status.

        private void SetTextsRefreshed()
        {

            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(LanguageLabel));
            RaisePropertyChanged(nameof(RegionLabel));
            RaisePropertyChanged(nameof(DatabasePathLabel));
            RaisePropertyChanged(nameof(QueuesLabel));
            RaisePropertyChanged(nameof(SaveLabel));

            for(int Index=0; Index<Queues.Count; Index++)
                Queues[Index].SetLabelRefreshed();

        }// Refreshes every text after a language change.

    }

}
