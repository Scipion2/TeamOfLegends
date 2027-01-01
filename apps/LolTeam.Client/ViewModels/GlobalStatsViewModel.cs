// Global statistics screen: summary cards for the team and a sortable table with one row per player, under shared filters.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Stats;
using LolTeam.Stats.Aggregation;
using LolTeam.Stats.Catalog;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;
using Microsoft.Data.Sqlite;

namespace LolTeam.Client.ViewModels
{

    public sealed class GlobalStatsViewModel : ViewModelBase, IPdfExportable
    {

        private const string NameColumnId="name";

        // Statistics shown as columns, in this order.
        private static readonly string[] ColumnStatIds={ "games", "winRate", "kda", "killParticipation", "creepScorePerMinute", "damagePerMinute", "visionScorePerMinute" };

        private readonly IStatsSource Source;
        private readonly Func<IReadOnlyDictionary<string, string>> GetMemberNames;
        private readonly INavigationService Navigation;
        private readonly ILocalizer Localizer;
        private readonly StatsAggregator Aggregator=new StatsAggregator();
        private IReadOnlyList<PlayerGameLine> Lines=new List<PlayerGameLine>();
        private IReadOnlyList<StatCardViewModel> CardList=new List<StatCardViewModel>();
        private IReadOnlyList<TableColumnViewModel> ColumnList=new List<TableColumnViewModel>();
        private IReadOnlyList<TableRowViewModel> RowList=new List<TableRowViewModel>();
        private AggregateStats? Total;
        private List<KeyValuePair<string, AggregateStats>> PlayerTotals=new List<KeyValuePair<string, AggregateStats>>();
        private string SortId="games";
        private bool SortDescending=true;
        private readonly StatsPdfExport? PdfExport;
        private string StatusText=string.Empty;
        private string ExportStatusText=string.Empty;

        public GlobalStatsViewModel(IStatsSource Source, Func<IReadOnlyDictionary<string, string>> GetMemberNames, StatsFilterViewModel Filter, INavigationService Navigation, ILocalizer Localizer, StatsPdfExport? PdfExport=null)
        {

            this.Source=Source;
            this.GetMemberNames=GetMemberNames;
            this.Filter=Filter;
            this.Navigation=Navigation;
            this.Localizer=Localizer;
            this.PdfExport=PdfExport;

            LoadCommand=new AsyncRelayCommand(SetLoadedAsync);
            Filter.Applied+=(Sender, Arguments)=>SetDisplayed();
            Navigation.CurrentChanged+=(Sender, Arguments)=>SetOpenedLoaded();
            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();
            SetColumnsBuilt();

        }// The data source, the names of the team members, the shared filters, and what to follow.

        public StatsFilterViewModel Filter { get; }

        public ICommand LoadCommand { get; }

        public IReadOnlyList<StatCardViewModel> Cards
        {

            get
            {

                return CardList;

            }

        }// Summary cards of the team.

        public IReadOnlyList<TableColumnViewModel> Columns
        {

            get
            {

                return ColumnList;

            }

        }// Headers of the table (the first one is the player).

        public IReadOnlyList<TableRowViewModel> Rows
        {

            get
            {

                return RowList;

            }

        }// One row per player, in the sort order.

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

        }// "Loading", "No game", an error, or empty when numbers are shown.

        public string ExportLabel
        {

            get
            {

                return Localizer.GetText("Pdf.Export");

            }

        }// Text of the export button.

        public string ExportStatus
        {

            get
            {

                return ExportStatusText;

            }

        }// Result of the last export.

        public bool IsExportAvailable
        {

            get
            {

                return PdfExport is not null;

            }

        }// The button is shown only when a PDF writer was given.

        public string GetPdfFileName()
        {

            return PdfExport is null ? string.Empty : PdfExport.GetFileName(Title);

        }// Suggested file name, with the title of the screen and the date.

        public string ExportDialogTitle
        {

            get
            {

                return Localizer.GetText("Pdf.SaveDialogTitle");

            }

        }// Title of the "save as" window.

        public string ExportFileTypeName
        {

            get
            {

                return Localizer.GetText("Pdf.FileType");

            }

        }// Name of the file type in the "save as" window.

        public bool SetPdfWritten(byte[] Png, Stream Output)
        {

            if(PdfExport is null)
                return false;

            try
            {

                PdfExport.SetWritten(Title, Png, Output);

                return true;

            }
            catch(Exception Error) when(Error is InvalidOperationException || Error is IOException || Error is NotSupportedException || Error is UnauthorizedAccessException)
            {

                SetExportFailed(Error.Message);

                return false;

            }

        }// Writes the PDF; a failure is shown as a message instead of closing the application.

        public void SetExportFailed(string Message)
        {

            ExportStatusText=Localizer.GetText("Pdf.Failed", Message);
            RaisePropertyChanged(nameof(ExportStatus));

        }// Shows why the export failed.

        public void SetExportSaved(string FileName)
        {

            ExportStatusText=Localizer.GetText("Pdf.Saved", FileName);
            RaisePropertyChanged(nameof(ExportStatus));

        }// Shows the name of the saved file.

        public string Title
        {

            get
            {

                return Localizer.GetText("Menu.GlobalStats");

            }

        }// Title of the screen.

        public string ByPlayerTitle
        {

            get
            {

                return Localizer.GetText("GlobalStats.ByPlayer");

            }

        }// Title of the table.

        public string SortColumnId
        {

            get
            {

                return SortId;

            }

        }// Identifier of the column the table is sorted by.

        public bool IsSortDescending
        {

            get
            {

                return SortDescending;

            }

        }// True when the biggest values come first.

        private void SetOpenedLoaded()
        {

            if(Navigation.Current==ScreenId.GlobalStats)
                LoadCommand.Execute(null);

        }// Reads the database each time the screen is opened (a collection may have added games).

        private async Task SetLoadedAsync(CancellationToken CancelToken)
        {

            Status=Localizer.GetText("GlobalStats.Loading");

            try
            {

                DateTimeOffset? First=null;
                DateTimeOffset? Last=null;

                // A wrong period (first day after last day) is refused when applying; until then the whole history is read.
                if(Filter.GetIsPeriodValid())
                {

                    StatsFilter Period=Filter.GetFilter();

                    First=Period.From;
                    Last=Period.To;

                }

                Lines=await Source.GetLinesAsync(First, Last, CancelToken);

            }
            catch(SqliteException Error)
            {

                Status=Localizer.GetText("GlobalStats.Error", Error.Message);

                return;

            }
            catch(IOException Error)
            {

                Status=Localizer.GetText("GlobalStats.Error", Error.Message);

                return;

            }
            catch(UnauthorizedAccessException Error)
            {

                Status=Localizer.GetText("GlobalStats.Error", Error.Message);

                return;

            }

            SetFilterListsFilled();
            SetDisplayed();

        }// Reads the lines for the chosen period, refreshes the player and champion lists, and shows the numbers.

        private void SetFilterListsFilled()
        {

            IReadOnlyDictionary<string, string> Names=GetMemberNames();
            List<KeyValuePair<string, string>> Members=new List<KeyValuePair<string, string>>();
            HashSet<string> Seen=new HashSet<string>();
            List<string> Champions=new List<string>();

            for(int Index=0; Index<Lines.Count; Index++)
            {

                if(Seen.Add(Lines[Index].Puuid))
                    Members.Add(new KeyValuePair<string, string>(Lines[Index].Puuid, PlayerNameFormatter.GetText(Lines[Index].Puuid, Names)));

                Champions.Add(Lines[Index].ChampionName);

            }

            Members.Sort((Left, Right)=>string.Compare(Left.Value, Right.Value, StringComparison.OrdinalIgnoreCase));
            Filter.SetPlayers(Members);
            Filter.SetChampions(Champions);

        }// The players and champions found in the games become the choices of the filter.

        private void SetDisplayed()
        {

            StatsFilter FilterValue=Filter.GetFilter();

            Total=Aggregator.GetAggregate(Lines, FilterValue);
            PlayerTotals=new List<KeyValuePair<string, AggregateStats>>(Aggregator.GetAggregatesByPlayer(Lines, FilterValue));
            Status=Total.Games==0 ? Localizer.GetText("GlobalStats.Empty") : string.Empty;
            SetResultsBuilt();

        }// Computes the totals for the current filter and shows them.

        private void SetResultsBuilt()
        {

            SetCardsBuilt();
            SetRowsBuilt();

        }// Rebuilds the cards and the rows from the computed totals.

        private void SetCardsBuilt()
        {

            List<StatCardViewModel> Cards=new List<StatCardViewModel>();

            if(Total is not null && Total.Games>0)
            {

                WinRateInterval Interval=WinRateInterval.GetWilsonInterval(Total.Wins, Total.Games, 0.95);

                Cards.Add(new StatCardViewModel(GetLabel("games"), GetText("games", Total), Localizer.GetText("GlobalStats.WinLoss", Total.Wins, Total.Losses)));
                Cards.Add(new StatCardViewModel(GetLabel("winRate"), GetText("winRate", Total), Localizer.GetText("GlobalStats.Interval", StatTextFormatter.GetText(Interval.Lower, StatFormat.Percentage, Localizer.Language), StatTextFormatter.GetText(Interval.Upper, StatFormat.Percentage, Localizer.Language))));
                Cards.Add(new StatCardViewModel(GetLabel("kda"), GetText("kda", Total), string.Empty));
                Cards.Add(new StatCardViewModel(GetLabel("creepScorePerMinute"), GetText("creepScorePerMinute", Total), string.Empty));

            }

            CardList=Cards;
            RaisePropertyChanged(nameof(Cards));

        }// Games, win rate (with its confidence interval), KDA and creep score per minute for the whole team.

        private void SetRowsBuilt()
        {

            IReadOnlyDictionary<string, string> Names=GetMemberNames();
            List<KeyValuePair<string, AggregateStats>> Sorted=new List<KeyValuePair<string, AggregateStats>>(PlayerTotals);

            Sorted.Sort((Left, Right)=>GetComparison(Left, Right, Names));

            List<TableRowViewModel> Rows=new List<TableRowViewModel>();

            for(int Index=0; Index<Sorted.Count; Index++)
            {

                List<string> Cells=new List<string>();

                for(int ColumnIndex=0; ColumnIndex<ColumnStatIds.Length; ColumnIndex++)
                    Cells.Add(GetText(ColumnStatIds[ColumnIndex], Sorted[Index].Value));

                Rows.Add(new TableRowViewModel(PlayerNameFormatter.GetText(Sorted[Index].Key, Names), Cells));

            }

            RowList=Rows;
            RaisePropertyChanged(nameof(Rows));

        }// One row per player, sorted by the chosen column.

        private int GetComparison(KeyValuePair<string, AggregateStats> Left, KeyValuePair<string, AggregateStats> Right, IReadOnlyDictionary<string, string> Names)
        {

            int Result;

            if(SortId==NameColumnId)
                Result=string.Compare(PlayerNameFormatter.GetText(Left.Key, Names), PlayerNameFormatter.GetText(Right.Key, Names), StringComparison.OrdinalIgnoreCase);
            else
                Result=GetValue(SortId, Left.Value).CompareTo(GetValue(SortId, Right.Value));

            if(SortDescending)
                Result=-Result;

            // Equal values: alphabetical order, so that the table does not jump around.
            return Result!=0 ? Result : string.Compare(PlayerNameFormatter.GetText(Left.Key, Names), PlayerNameFormatter.GetText(Right.Key, Names), StringComparison.OrdinalIgnoreCase);

        }// Order of two players for the current sort.

        private static double GetValue(string StatId, AggregateStats Stats)
        {

            StatDefinition? Definition=StatCatalog.GetById(StatId);

            return Definition is null ? 0 : Definition.GetValue(Stats);

        }// Value of a statistic (0 for an unknown identifier).

        private string GetText(string StatId, AggregateStats Stats)
        {

            StatDefinition? Definition=StatCatalog.GetById(StatId);

            if(Definition is null)
                return string.Empty;

            return StatTextFormatter.GetText(Definition.GetValue(Stats), Definition.Format, Localizer.Language);

        }// Value of a statistic as text.

        private string GetLabel(string StatId)
        {

            StatDefinition? Definition=StatCatalog.GetById(StatId);

            return Definition is null ? StatId : Localizer.GetText(Definition.LabelKey);

        }// Name of a statistic in the current language.

        private void SetColumnsBuilt()
        {

            List<TableColumnViewModel> Columns=new List<TableColumnViewModel>();

            Columns.Add(GetColumn(NameColumnId, Localizer.GetText("GlobalStats.Player"), 200));

            for(int Index=0; Index<ColumnStatIds.Length; Index++)
                Columns.Add(GetColumn(ColumnStatIds[Index], GetLabel(ColumnStatIds[Index]), 120));

            ColumnList=Columns;
            RaisePropertyChanged(nameof(Columns));

        }// Builds the headers, with the arrow on the sorted one.

        private TableColumnViewModel GetColumn(string Id, string Label, double Width)
        {

            string Arrow=Id==SortId ? (SortDescending ? "▼" : "▲") : string.Empty;

            return new TableColumnViewModel(Id, Label, Arrow, Width, new RelayCommand(()=>SetSortedBy(Id)));

        }// A header whose command sorts the table by this column.

        private void SetSortedBy(string Id)
        {

            // Same column again: reverse the order. New column: names start A to Z, numbers start with the biggest.
            if(Id==SortId)
                SortDescending=!SortDescending;
            else
            {

                SortId=Id;
                SortDescending=Id!=NameColumnId;

            }

            SetColumnsBuilt();
            SetRowsBuilt();

        }// Sorts the table by a column (a second click reverses the order).

        private void SetTextsRefreshed()
        {

            SetColumnsBuilt();
            SetResultsBuilt();

            if(Total is not null && Total.Games==0)
                Status=Localizer.GetText("GlobalStats.Empty");

            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(ExportLabel));
            RaisePropertyChanged(nameof(ByPlayerTitle));

        }// Refreshes every text after a language change.

    }

}
