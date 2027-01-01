// One of the ten places of the team: the Riot ID being typed, who holds the place now, and the buttons to fill or empty it.
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using LolTeam.Client.Services;
using LolTeam.Contracts.Enums;

namespace LolTeam.Client.ViewModels
{

    public sealed class TeamSlotViewModel : ViewModelBase
    {

        private readonly ILocalizer Localizer;
        private string RiotIdInput=string.Empty;
        private string HolderText=string.Empty;
        private string StatusMessage=string.Empty;

        public TeamSlotViewModel(SlotKind Kind, int Index, ILocalizer Localizer, Func<TeamSlotViewModel, CancellationToken, Task> SetAction, Func<TeamSlotViewModel, CancellationToken, Task> ClearAction)
        {

            this.Kind=Kind;
            this.Index=Index;
            this.Localizer=Localizer;

            SetCommand=new AsyncRelayCommand(CancelToken=>SetAction(this, CancelToken));
            ClearCommand=new AsyncRelayCommand(CancelToken=>ClearAction(this, CancelToken));
            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();

        }// The place (kind and index inside the kind), and what to do when the buttons are pressed.

        public SlotKind Kind { get; }

        public int Index { get; }

        public ICommand SetCommand { get; }

        public ICommand ClearCommand { get; }

        public string Label
        {

            get
            {

                return Localizer.GetText("Team.Slot."+Kind, Index+1);

            }

        }// Name of the place in the current language ("Player 1"...).

        public string RiotId
        {

            get
            {

                return RiotIdInput;

            }

            set
            {

                SetField(ref RiotIdInput, value);

            }

        }// The Riot ID typed by the user ("Name#TAG").

        public string Holder
        {

            get
            {

                return HolderText.Length==0 ? Localizer.GetText("Team.SlotEmpty") : HolderText;

            }

        }// Riot ID of the member holding the place, or "(empty)".

        public string Status
        {

            get
            {

                return StatusMessage;

            }

            set
            {

                SetField(ref StatusMessage, value);

            }

        }// Result of the last action on this place.

        public string SetLabel
        {

            get
            {

                return Localizer.GetText("Team.SetSlot");

            }

        }// Label of the confirm button.

        public string ClearLabel
        {

            get
            {

                return Localizer.GetText("Team.ClearSlot");

            }

        }// Label of the clear button.

        public void SetHolder(string? GameName, string? TagLine)
        {

            HolderText=string.IsNullOrEmpty(GameName) ? string.Empty : GameName+"#"+TagLine;
            RaisePropertyChanged(nameof(Holder));

        }// Shows who holds the place (null or empty when nobody does).

        private void SetTextsRefreshed()
        {

            RaisePropertyChanged(nameof(Label));
            RaisePropertyChanged(nameof(Holder));
            RaisePropertyChanged(nameof(SetLabel));
            RaisePropertyChanged(nameof(ClearLabel));

        }// Refreshes every text after a language change.

    }

}
