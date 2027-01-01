// The filters shared by the statistics screens: period, queues, players, positions, champion, substitutes and remakes.
using System;
using System.Collections.Generic;
using System.Windows.Input;
using LolTeam.Client.Services;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Filters;

namespace LolTeam.Client.ViewModels
{

    public sealed class StatsFilterViewModel : ViewModelBase
    {

        private static readonly QueueKind[] FilterQueueKinds={ QueueKind.SoloQueue, QueueKind.Flex, QueueKind.Tournament, QueueKind.Clash };
        private static readonly GamePosition[] FilterPositions={ GamePosition.Top, GamePosition.Jungle, GamePosition.Middle, GamePosition.Bottom, GamePosition.Utility };

        private readonly ILocalizer Localizer;
        private readonly TimeZoneInfo Zone;
        private List<FilterOptionViewModel> PlayerOptions=new List<FilterOptionViewModel>();
        private List<string> ChampionList=new List<string>();
        private IReadOnlyList<string> Champions=new List<string>();
        private IReadOnlyList<string> Substitutes=new List<string>();
        private DateTime? From;
        private DateTime? To;
        private int ChampionIndex;
        private int SubstituteIndex;
        private bool Remakes;
        private string StatusText=string.Empty;

        public StatsFilterViewModel(ILocalizer Localizer, TimeZoneInfo? Zone=null)
        {

            this.Localizer=Localizer;
            this.Zone=Zone??TimeZoneInfo.Local;

            List<FilterOptionViewModel> QueueOptions=new List<FilterOptionViewModel>();
            List<FilterOptionViewModel> PositionOptions=new List<FilterOptionViewModel>();

            for(int Index=0; Index<FilterQueueKinds.Length; Index++)
            {

                QueueKind Kind=FilterQueueKinds[Index];

                QueueOptions.Add(new FilterOptionViewModel(Kind.ToString(), ()=>Localizer.GetText("Settings.Queue."+Kind), true));

            }

            for(int Index=0; Index<FilterPositions.Length; Index++)
            {

                GamePosition Position=FilterPositions[Index];

                PositionOptions.Add(new FilterOptionViewModel(Position.ToString(), ()=>Localizer.GetText("Position."+Position), true));

            }

            Queues=QueueOptions;
            Positions=PositionOptions;
            ApplyCommand=new RelayCommand(SetApplied);
            ResetCommand=new RelayCommand(SetReset);
            SetChoicesBuilt();
            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();

        }// Builds the fixed options (queues, positions) and the choice lists; everything starts unrestricted.

        public event EventHandler? Applied;// Raised when the user applies a valid filter (or resets it), so that the screen shows the new numbers.

        public IReadOnlyList<FilterOptionViewModel> Queues { get; }

        public IReadOnlyList<FilterOptionViewModel> Positions { get; }

        public IReadOnlyList<FilterOptionViewModel> Players
        {

            get
            {

                return PlayerOptions;

            }

        }// One option per team member seen in the games.

        public IReadOnlyList<string> ChampionChoices
        {

            get
            {

                return Champions;

            }

        }// "All champions" followed by the champions seen in the games.

        public IReadOnlyList<string> SubstituteChoices
        {

            get
            {

                return Substitutes;

            }

        }// All players, starters only, substitutes only.

        public ICommand ApplyCommand { get; }

        public ICommand ResetCommand { get; }

        public DateTime? FromDate
        {

            get
            {

                return From;

            }

            set
            {

                SetField(ref From, value);

            }

        }// First day to count (included), or null.

        public DateTime? ToDate
        {

            get
            {

                return To;

            }

            set
            {

                SetField(ref To, value);

            }

        }// Last day to count (included), or null.

        public int SelectedChampionIndex
        {

            get
            {

                return ChampionIndex;

            }

            set
            {

                // A list that is rebuilt makes the control send -1: it is ignored, the screen reads the index again.
                if(value>=0)
                    SetField(ref ChampionIndex, value);

            }

        }// Index in ChampionChoices; 0 means every champion.

        public int SelectedSubstituteIndex
        {

            get
            {

                return SubstituteIndex;

            }

            set
            {

                if(value>=0)
                    SetField(ref SubstituteIndex, value);

            }

        }// Index in SubstituteChoices.

        public bool IncludeRemakes
        {

            get
            {

                return Remakes;

            }

            set
            {

                SetField(ref Remakes, value);

            }

        }// True to count remakes (games under five minutes or ended by early surrender).

        public string Status
        {

            get
            {

                return StatusText;

            }

            private set
            {

                SetField(ref StatusText, value);

            }

        }// Message about the filter (for example a period that ends before it starts).

        public string Title
        {

            get
            {

                return Localizer.GetText("Filter.Title");

            }

        }// Title of the filter block.

        public string FromLabel
        {

            get
            {

                return Localizer.GetText("Filter.From");

            }

        }// Label of the first day.

        public string ToLabel
        {

            get
            {

                return Localizer.GetText("Filter.To");

            }

        }// Label of the last day.

        public string QueuesLabel
        {

            get
            {

                return Localizer.GetText("Filter.Queues");

            }

        }// Label of the queue list.

        public string PositionsLabel
        {

            get
            {

                return Localizer.GetText("Filter.Positions");

            }

        }// Label of the position list.

        public string PlayersLabel
        {

            get
            {

                return Localizer.GetText("Filter.Players");

            }

        }// Label of the player list.

        public string ChampionLabel
        {

            get
            {

                return Localizer.GetText("Filter.Champion");

            }

        }// Label of the champion choice.

        public string SubstitutesLabel
        {

            get
            {

                return Localizer.GetText("Filter.Substitutes");

            }

        }// Label of the substitute choice.

        public string IncludeRemakesLabel
        {

            get
            {

                return Localizer.GetText("Filter.IncludeRemakes");

            }

        }// Label of the remakes check box.

        public string ApplyLabel
        {

            get
            {

                return Localizer.GetText("Filter.Apply");

            }

        }// Label of the apply button.

        public string ResetLabel
        {

            get
            {

                return Localizer.GetText("Filter.Reset");

            }

        }// Label of the reset button.

        public bool GetIsPeriodValid()
        {

            return From is null || To is null || From.Value.Date<=To.Value.Date;

        }// False when the first day is after the last day.

        public StatsFilter GetFilter()
        {

            return new StatsFilter
            {

                From=GetStartOfDay(From),
                To=GetEndOfDay(To),
                QueueKinds=GetSelectedQueueKinds(),
                Puuids=GetSelectedPuuids(),
                Positions=GetSelectedPositions(),
                ChampionNames=ChampionIndex>0 && ChampionIndex<=ChampionList.Count ? new HashSet<string> { ChampionList[ChampionIndex-1] } : null,
                SubstituteDisplay=(SubstituteDisplay)Math.Min(SubstituteIndex, 2),
                IncludeRemakes=Remakes,

            };

        }// The filter the aggregation code understands; "everything selected" means "no restriction".

        public void SetPlayers(IReadOnlyList<KeyValuePair<string, string>> Members)
        {

            HashSet<string> Known=new HashSet<string>();
            HashSet<string> Unselected=new HashSet<string>();

            for(int Index=0; Index<PlayerOptions.Count; Index++)
            {

                Known.Add(PlayerOptions[Index].Key);

                if(!PlayerOptions[Index].IsSelected)
                    Unselected.Add(PlayerOptions[Index].Key);

            }

            List<FilterOptionViewModel> Options=new List<FilterOptionViewModel>();

            for(int Index=0; Index<Members.Count; Index++)
            {

                string Name=Members[Index].Value;
                bool IsSelected=!Known.Contains(Members[Index].Key) || !Unselected.Contains(Members[Index].Key);

                Options.Add(new FilterOptionViewModel(Members[Index].Key, ()=>Name, IsSelected));

            }

            PlayerOptions=Options;
            RaisePropertyChanged(nameof(Players));

        }// Replaces the player list; players already unchecked stay unchecked, new ones start checked.

        public void SetChampions(IReadOnlyList<string> Names)
        {

            string Previous=ChampionIndex>0 && ChampionIndex<=ChampionList.Count ? ChampionList[ChampionIndex-1] : string.Empty;
            List<string> Sorted=new List<string>();

            for(int Index=0; Index<Names.Count; Index++)
            {

                if(!string.IsNullOrEmpty(Names[Index]) && !Sorted.Contains(Names[Index]))
                    Sorted.Add(Names[Index]);

            }

            Sorted.Sort(StringComparer.OrdinalIgnoreCase);
            ChampionList=Sorted;

            int NewIndex=Previous.Length==0 ? 0 : Sorted.IndexOf(Previous)+1;

            ChampionIndex=NewIndex;
            SetChampionChoicesBuilt();

        }// Replaces the champion list; the chosen champion stays chosen when it is still there.

        private DateTimeOffset? GetStartOfDay(DateTime? Day)
        {

            if(Day is null)
                return null;

            DateTime Start=DateTime.SpecifyKind(Day.Value.Date, DateTimeKind.Unspecified);

            return new DateTimeOffset(Start, Zone.GetUtcOffset(Start));

        }// 00:00:00 of the day in the chosen time zone.

        private DateTimeOffset? GetEndOfDay(DateTime? Day)
        {

            if(Day is null)
                return null;

            DateTime End=DateTime.SpecifyKind(Day.Value.Date, DateTimeKind.Unspecified).AddHours(23).AddMinutes(59).AddSeconds(59);

            return new DateTimeOffset(End, Zone.GetUtcOffset(End));

        }// 23:59:59 of the day in the chosen time zone (both ends of the period are included).

        private HashSet<QueueKind>? GetSelectedQueueKinds()
        {

            HashSet<QueueKind> Selected=new HashSet<QueueKind>();

            for(int Index=0; Index<Queues.Count; Index++)
            {

                if(Queues[Index].IsSelected)
                    Selected.Add(FilterQueueKinds[Index]);

            }

            return Selected.Count==Queues.Count ? null : Selected;

        }// The chosen queues, or null when all are chosen.

        private HashSet<GamePosition>? GetSelectedPositions()
        {

            HashSet<GamePosition> Selected=new HashSet<GamePosition>();

            for(int Index=0; Index<Positions.Count; Index++)
            {

                if(Positions[Index].IsSelected)
                    Selected.Add(FilterPositions[Index]);

            }

            return Selected.Count==Positions.Count ? null : Selected;

        }// The chosen positions, or null when all are chosen.

        private HashSet<string>? GetSelectedPuuids()
        {

            HashSet<string> Selected=new HashSet<string>();

            for(int Index=0; Index<PlayerOptions.Count; Index++)
            {

                if(PlayerOptions[Index].IsSelected)
                    Selected.Add(PlayerOptions[Index].Key);

            }

            return Selected.Count==PlayerOptions.Count ? null : Selected;

        }// The chosen players, or null when all are chosen.

        private void SetApplied()
        {

            if(!GetIsPeriodValid())
            {

                Status=Localizer.GetText("Filter.InvalidPeriod");

                return;

            }

            Status=string.Empty;
            Applied?.Invoke(this, EventArgs.Empty);

        }// Tells the screen to recompute, unless the period is wrong.

        private void SetReset()
        {

            FromDate=null;
            ToDate=null;
            SelectedChampionIndex=0;
            SelectedSubstituteIndex=0;
            IncludeRemakes=false;

            for(int Index=0; Index<Queues.Count; Index++)
                Queues[Index].IsSelected=true;

            for(int Index=0; Index<Positions.Count; Index++)
                Positions[Index].IsSelected=true;

            for(int Index=0; Index<PlayerOptions.Count; Index++)
                PlayerOptions[Index].IsSelected=true;

            SetApplied();

        }// Back to "everything", then recompute.

        private void SetChoicesBuilt()
        {

            SetChampionChoicesBuilt();
            SetSubstituteChoicesBuilt();

        }// Builds both choice lists.

        private void SetChampionChoicesBuilt()
        {

            List<string> Choices=new List<string> { Localizer.GetText("Filter.AllChampions") };

            Choices.AddRange(ChampionList);
            Champions=Choices;
            RaisePropertyChanged(nameof(ChampionChoices));
            RaisePropertyChanged(nameof(SelectedChampionIndex));

        }// "All champions" first, then the names.

        private void SetSubstituteChoicesBuilt()
        {

            Substitutes=new List<string>
            {

                Localizer.GetText("Filter.Substitute.All"),
                Localizer.GetText("Filter.Substitute.StartersOnly"),
                Localizer.GetText("Filter.Substitute.SubstitutesOnly"),

            };

            RaisePropertyChanged(nameof(SubstituteChoices));
            RaisePropertyChanged(nameof(SelectedSubstituteIndex));

        }// All, starters only, substitutes only (same order as the SubstituteDisplay enumeration).

        private void SetTextsRefreshed()
        {

            SetChoicesBuilt();

            for(int Index=0; Index<Queues.Count; Index++)
                Queues[Index].SetLabelRefreshed();

            for(int Index=0; Index<Positions.Count; Index++)
                Positions[Index].SetLabelRefreshed();

            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(FromLabel));
            RaisePropertyChanged(nameof(ToLabel));
            RaisePropertyChanged(nameof(QueuesLabel));
            RaisePropertyChanged(nameof(PositionsLabel));
            RaisePropertyChanged(nameof(PlayersLabel));
            RaisePropertyChanged(nameof(ChampionLabel));
            RaisePropertyChanged(nameof(SubstitutesLabel));
            RaisePropertyChanged(nameof(IncludeRemakesLabel));
            RaisePropertyChanged(nameof(ApplyLabel));
            RaisePropertyChanged(nameof(ResetLabel));

        }// Refreshes every text after a language change.

    }

}
