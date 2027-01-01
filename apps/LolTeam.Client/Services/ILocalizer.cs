// Gives access to the texts of the interface in the current language.
using System;
using System.Collections.Generic;

namespace LolTeam.Client.Services
{

    public interface ILocalizer
    {

        string Language { get; }// Code of the current language ("fr" or "en").

        event EventHandler? LanguageChanged;// Raised after the language changed, so that texts can be read again.

        string GetText(string Key);// Text of a key in the current language; "!Key!" when the key does not exist.

        string GetText(string Key, params object[] Arguments);// Same, with the arguments inserted in the text.

        IReadOnlyList<string> GetSupportedLanguages();// Codes of the languages the interface is translated in.

        void SetLanguage(string Language);// Changes the language; an unknown code falls back to French.

    }

}
