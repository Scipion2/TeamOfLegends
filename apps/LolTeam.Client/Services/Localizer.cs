// Reads the texts of the interface from the embedded resource files (French is the default language).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace LolTeam.Client.Services
{

    public sealed class Localizer : ILocalizer
    {

        public const string DefaultLanguage="fr";

        private static readonly string[] SupportedLanguages={ "fr", "en" };

        private readonly ResourceManager Resources=new ResourceManager("LolTeam.Client.Resources.Strings", typeof(Localizer).Assembly);
        private CultureInfo Culture=CultureInfo.GetCultureInfo(DefaultLanguage);

        public string Language
        {

            get
            {

                return Culture.TwoLetterISOLanguageName;

            }

        }// Code of the current language.

        public event EventHandler? LanguageChanged;

        public string GetText(string Key)
        {

            return Resources.GetString(Key, Culture)??"!"+Key+"!";

        }// Text of the key, or the key between exclamation marks.

        public string GetText(string Key, params object[] Arguments)
        {

            return string.Format(Culture, GetText(Key), Arguments);

        }// Text with its arguments inserted.

        public IReadOnlyList<string> GetSupportedLanguages()
        {

            return SupportedLanguages;

        }// French and English.

        public void SetLanguage(string Language)
        {

            string Code=Array.IndexOf(SupportedLanguages, Language)>=0 ? Language : DefaultLanguage;

            if(Code==this.Language)
                return;

            Culture=CultureInfo.GetCultureInfo(Code);
            LanguageChanged?.Invoke(this, EventArgs.Empty);

        }// Changes the language and tells the listeners.

        public ResourceSet? GetResourceSet(string Language)
        {

            return Resources.GetResourceSet(CultureInfo.GetCultureInfo(Language), true, false);

        }// All the texts of one language (used by the tests to compare the two languages).

    }

}
