// A queue the user can choose to collect: a kind and a check box.
using System;
using LolTeam.Contracts.Enums;
using LolTeam.Client.Services;

namespace LolTeam.Client.ViewModels
{

    public sealed class QueueOptionViewModel : ViewModelBase
    {

        private readonly ILocalizer Localizer;
        private bool Selected;

        public QueueOptionViewModel(QueueKind Kind, bool IsSelected, ILocalizer Localizer)
        {

            this.Kind=Kind;
            this.Localizer=Localizer;
            Selected=IsSelected;

        }// The kind of queue and its initial state.

        public QueueKind Kind { get; }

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

        }// True when the queue is collected.

        public string Label
        {

            get
            {

                return Localizer.GetText("Settings.Queue."+Kind);

            }

        }// Name of the queue in the current language.

        public void SetLabelRefreshed()
        {

            RaisePropertyChanged(nameof(Label));

        }// Tells the screen to read the label again after a language change.

    }

}
