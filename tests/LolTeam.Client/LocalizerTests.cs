// Tests of the texts of the interface.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Resources;
using LolTeam.Client.Services;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class LocalizerTests
    {

        private static HashSet<string> GetKeys(Localizer Localizer, string Language)
        {

            ResourceSet Set=Localizer.GetResourceSet(Language)!;
            HashSet<string> Keys=new HashSet<string>();

            foreach(DictionaryEntry Entry in Set)// allow-standard: ResourceSet only offers a non-generic enumerator
                Keys.Add((string)Entry.Key);

            return Keys;

        }// Every key of a language.

        [Fact]
        public void DefaultLanguageIsFrench()
        {

            Localizer Localizer=new Localizer();

            Assert.Equal("fr", Localizer.Language);
            Assert.Equal("Paramètres", Localizer.GetText("Menu.Settings"));

        }// French first.

        [Fact]
        public void EnglishCanBeChosenAndTellsTheListeners()
        {

            Localizer Localizer=new Localizer();
            int Notifications=0;

            Localizer.LanguageChanged+=(Sender, Arguments)=>Notifications++;
            Localizer.SetLanguage("en");
            Localizer.SetLanguage("en");

            Assert.Equal("en", Localizer.Language);
            Assert.Equal("Settings", Localizer.GetText("Menu.Settings"));
            Assert.Equal(1, Notifications);

        }// Setting the same language twice notifies once.

        [Fact]
        public void UnknownLanguageFallsBackToFrench()
        {

            Localizer Localizer=new Localizer();

            Localizer.SetLanguage("en");
            Localizer.SetLanguage("xx");

            Assert.Equal("fr", Localizer.Language);

        }// No crash on a bad code.

        [Fact]
        public void UnknownKeyIsVisible()
        {

            Assert.Equal("!No.Such.Key!", new Localizer().GetText("No.Such.Key"));

        }// A missing translation is easy to spot.

        [Fact]
        public void ArgumentsAreInserted()
        {

            Localizer Localizer=new Localizer();

            Localizer.SetLanguage("en");

            Assert.Equal("Saving failed: disk full", Localizer.GetText("Settings.SaveFailed", "disk full"));

        }// Placeholders of the text.

        [Fact]
        public void BothLanguagesHaveExactlyTheSameKeys()
        {

            Localizer Localizer=new Localizer();

            Assert.True(GetKeys(Localizer, "fr").SetEquals(GetKeys(Localizer, "en")));
            Assert.True(GetKeys(Localizer, "fr").Count>10);

        }// A key missing in one language would show "!Key!" to those users.

    }

}
