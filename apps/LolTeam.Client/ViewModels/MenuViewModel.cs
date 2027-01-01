// Side menu: the list of screens; each entry opens its screen.
using System;
using System.Collections.Generic;
using LolTeam.Client.Services;

namespace LolTeam.Client.ViewModels
{

    public sealed class MenuViewModel : ViewModelBase
    {

        private readonly ILocalizer Localizer;

        public MenuViewModel(INavigationService Navigation, ILocalizer Localizer)
        {

            this.Localizer=Localizer;

            Items=new List<MenuItemViewModel>
            {

                new MenuItemViewModel(ScreenId.Settings, "Menu.Settings", Localizer, Navigation),
                new MenuItemViewModel(ScreenId.TeamSettings, "Menu.TeamSettings", Localizer, Navigation),
                new MenuItemViewModel(ScreenId.Database, "Menu.Database", Localizer, Navigation),
                new MenuItemViewModel(ScreenId.GlobalStats, "Menu.GlobalStats", Localizer, Navigation),
                new MenuItemViewModel(ScreenId.DetailedStats, "Menu.DetailedStats", Localizer, Navigation),
                new MenuItemViewModel(ScreenId.Contact, "Menu.Contact", Localizer, Navigation),

            };

            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();

        }// Builds the entries and follows language changes.

        public IReadOnlyList<MenuItemViewModel> Items { get; }

        public string Title
        {

            get
            {

                return Localizer.GetText("Menu.Title");

            }

        }// Title of the menu in the current language.

        private void SetTextsRefreshed()
        {

            RaisePropertyChanged(nameof(Title));

            for(int Index=0; Index<Items.Count; Index++)
                Items[Index].SetTitleRefreshed();

        }// Refreshes every text after a language change.

    }

}
