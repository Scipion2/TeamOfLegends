// One check box of a filter: a key, a label that follows the language, and a state.
using System;

namespace LolTeam.Client.ViewModels
{

    public sealed class FilterOptionViewModel : ViewModelBase
    {

        private readonly Func<string> GetLabelFunction;
        private bool Selected;

        public FilterOptionViewModel(string Key, Func<string> GetLabelFunction, bool IsSelected)
        {

            this.Key=Key;
            this.GetLabelFunction=GetLabelFunction;
            Selected=IsSelected;

        }// The key, how to read the label, and the initial state.

        public string Key { get; }

        public string Label
        {

            get
            {

                return GetLabelFunction();

            }

        }// Text next to the check box, in the current language.

        public bool IsSelected
        {

            get
            {

                return Selected;

            }

            set
            {

                SetField(ref Selected, value);

            }

        }// True when the option is kept by the filter.

        public void SetLabelRefreshed()
        {

            RaisePropertyChanged(nameof(Label));

        }// Tells the screen to read the label again after a language change.

    }

}
