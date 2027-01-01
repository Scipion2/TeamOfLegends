// Remembers which screen is shown.
using System;

namespace LolTeam.Client.Services
{

    public interface INavigationService
    {

        ScreenId Current { get; }// The screen shown now.

        event EventHandler? CurrentChanged;// Raised when another screen is chosen.

        void SetCurrent(ScreenId Screen);// Shows a screen; nothing happens if it is already shown.

    }

}
