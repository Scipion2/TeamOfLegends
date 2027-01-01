// Screen of a feature that does not exist yet: a title and "coming soon".
using System;
using LolTeam.Client.Services;

namespace LolTeam.Client.ViewModels
{

    public sealed class PlaceholderViewModel : ViewModelBase
    {

        private readonly ILocalizer Localizer;
        private readonly string TitleKey;

        public PlaceholderViewModel(ScreenId Screen, string TitleKey, ILocalizer Localizer)
        {

            this.Screen=Screen;
            this.TitleKey=TitleKey;
            this.Localizer=Localizer;
            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();

        }// The screen it stands for and the key of its title.

        public ScreenId Screen { get; }

        public string Title
        {

            get
            {

                return Localizer.GetText(TitleKey);

            }

        }// Title in the current language.

        public string Message
        {

            get
            {

                return Localizer.GetText("Placeholder.ComingSoon");

            }

        }// "Coming soon" in the current language.

        private void SetTextsRefreshed()
        {

            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(Message));

        }// Refreshes every text after a language change.

    }

}
