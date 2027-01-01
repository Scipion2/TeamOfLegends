// Reads and writes the settings. The file is tiny, so the calls are synchronous.
using System;

namespace LolTeam.Client.Services
{

    public interface ISettingsStore
    {

        AppSettings GetSettings();// Saved settings, or the defaults when nothing is saved or the file is unreadable.

        void SetSettings(AppSettings Settings);// Saves the settings (the file is never left half written).

    }

}
