// One entry of the side menu.
using System;
using System.Windows.Input;
using LolTeam.Client.Services;

namespace LolTeam.Client.ViewModels
{

    public sealed class MenuItemViewModel : ViewModelBase
    {

        private readonly ILocalizer Localizer;
        private readonly string TitleKey;

        public MenuItemViewModel(ScreenId Screen, string TitleKey, ILocalizer Localizer, INavigationService Navigation)
        {

            this.Screen=Screen;
            this.TitleKey=TitleKey;
            this.Localizer=Localizer;
            OpenCommand=new RelayCommand(()=>Navigation.SetCurrent(Screen));

        }// The screen it opens and the key of its title.

        public ICommand OpenCommand { get; }

        public ScreenId Screen { get; }

        public string Title
        {

            get
            {

                return Localizer.GetText(TitleKey);

            }

        }// Title in the current language.

        public void SetTitleRefreshed()
        {

            RaisePropertyChanged(nameof(Title));

        }// Tells the screen to read the title again after a language change.

    }

}
