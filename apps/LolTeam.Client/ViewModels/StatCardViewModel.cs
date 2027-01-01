// A summary card: a label, a big value and a small detail line.
using System;

namespace LolTeam.Client.ViewModels
{

    public sealed class StatCardViewModel
    {

        public StatCardViewModel(string Label, string Value, string Detail)
        {

            this.Label=Label;
            this.Value=Value;
            this.Detail=Detail;

        }// The three texts, already in the current language.

        public string Label { get; }

        public string Value { get; }

        public string Detail { get; }

    }

}
