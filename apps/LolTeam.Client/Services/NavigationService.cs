// Simple implementation: the current screen and a notification.
using System;

namespace LolTeam.Client.Services
{

    public sealed class NavigationService : INavigationService
    {

        public ScreenId Current { get; private set; }=ScreenId.Settings;

        public event EventHandler? CurrentChanged;

        public void SetCurrent(ScreenId Screen)
        {

            if(Screen==Current)
                return;

            Current=Screen;
            CurrentChanged?.Invoke(this, EventArgs.Empty);

        }// Changes the screen and tells the listeners.

    }

}
