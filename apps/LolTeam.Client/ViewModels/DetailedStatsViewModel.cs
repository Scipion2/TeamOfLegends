// Detailed statistics screen: the user picks a statistic and a kind of chart, under the filters shared with the global screen.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using LolTeam.Client.Charts;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Champions;
using LolTeam.Client.Services.Stats;
using LolTeam.Stats.Aggregation;
using LolTeam.Stats.Catalog;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;
using Microsoft.Data.Sqlite;

namespace LolTeam.Client.ViewModels
{

    public sealed class DetailedStatsViewModel : ViewModelBase, IPdfExportable
    {

        // Most slices of a pie (the others are gathered in one) and most champions of a bar chart.
        private const int MaxPieSlices=6;
        private const int MaxChampionBars=10;

        private static readonly DetailedChartKind[] ChartKinds={ DetailedChartKind.BarsByPlayer, DetailedChartKind.LineOverTime, DetailedChartKind.BarsByChampion, DetailedChartKind.PieByChampion, DetailedChartKind.PieByPlayer };

        private readonly IStatsSource Source;
        private readonly Func<IReadOnlyDictionary<string, string>> GetMemberNames;
        private readonly INavigationService Navigation;
        private readonly ILocalizer Localizer;
        private readonly IChampionNames ChampionNameProvider;
        private readonly TimeZoneInfo Zone;
        private readonly StatsAggregator Aggregator=new StatsAggregator();
        private readonly StatsTimeSeries TimeSeries=new StatsTimeSeries();
        private readonly StatsShares Shares=new StatsShares();
        private IReadOnlyList<PlayerGameLine> Lines=new List<PlayerGameLine>();
        private List<string> StatisticLabels=new List<string>();
        private List<string> KindLabels=new List<string>();
        private IReadOnlyList<ChartItem> Items=new List<ChartItem>();
        private int StatisticIndex;
        private int KindIndex;
        private int OthersPosition=-1;
        private readonly StatsPdfExport? PdfExport;
        private string StatusText=string.Empty;
        private string ExportStatusText=string.Empty;

        public DetailedStatsViewModel(IStatsSource Source, Func<IReadOnlyDictionary<string, string>> GetMemberNames, StatsFilterViewModel Filter, INavigationService Navigation, ILocalizer Localizer, TimeZoneInfo? Zone=null, StatsPdfExport? PdfExport=null, IChampionNames? ChampionNameProvider=null)
        {

            this.ChampionNameProvider=ChampionNameProvider??new ChampionNames(Localizer);
            this.Source=Source;
            this.GetMemberNames=GetMemberNames;
            this.Filter=Filter;
            this.Navigation=Navigation;
            this.Localizer=Localizer;
            this.PdfExport=PdfExport;
            this.Zone=Zone??TimeZoneInfo.Local;

            LoadCommand=new AsyncRelayCommand(SetLoadedAsync);
            Filter.Applied+=(Sender, Arguments)=>SetChartBuilt();
            Navigation.CurrentChanged+=(Sender, Arguments)=>SetOpenedLoaded();
            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();
            SetChoicesBuilt();

        }// The data source, the names of the team members, the shared filters, and what to follow.

        public StatsFilterViewModel Filter { get; }

        public ICommand LoadCommand { get; }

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

                return Localizer.GetText("Menu.DetailedStats");

            }

        }// Title of the screen.

        public string StatisticLabel
        {

            get
            {

                return Localizer.GetText("DetailedStats.Statistic");

            }

        }// Caption of the statistic list.

        public string KindLabel
        {

            get
            {

                return Localizer.GetText("DetailedStats.ChartType");

            }

        }// Caption of the chart type list.

        public IReadOnlyList<string> StatisticChoices
        {

            get
            {

                return StatisticLabels;

            }

        }// Names of the statistics, in catalog order.

        public IReadOnlyList<string> KindChoices
        {

            get
            {

                return KindLabels;

            }

        }// Names of the chart types, in the order of DetailedChartKind.

        public int SelectedStatisticIndex
        {

            get
            {

                return StatisticIndex;

            }

            set
            {

                // A list that is rebuilt makes the control send -1: it is ignored, the screen reads the index again.
                if(value>=0 && SetField(ref StatisticIndex, value))
                    SetChartBuilt();

            }

        }// Index of the chosen statistic in StatisticChoices.

        public int SelectedKindIndex
        {

            get
            {

                return KindIndex;

            }

            set
            {

                if(value>=0 && SetField(ref KindIndex, value))
                    SetChartBuilt();

            }

        }// Index of the chosen chart type in KindChoices.

        public DetailedChartKind Kind
        {

            get
            {

                return ChartKinds[KindIndex];

            }

        }// The chart type that is chosen.

        public bool IsBarChart
        {

            get
            {

                return Kind==DetailedChartKind.BarsByPlayer || Kind==DetailedChartKind.BarsByChampion;

            }

        }// True when the bar chart is the one shown.

        public bool IsLineChart
        {

            get
            {

                return Kind==DetailedChartKind.LineOverTime;

            }

        }// True when the line chart is the one shown.

        public bool IsPieChart
        {

            get
            {

                return Kind==DetailedChartKind.PieByChampion || Kind==DetailedChartKind.PieByPlayer;

            }

        }// True when the pie chart is the one shown.

        public bool IsStatisticChosen
        {

            get
            {

                return !IsPieChart;

            }

        }// False for a pie: it always shows the share of games, so the statistic list does not apply.

        public IReadOnlyList<ChartItem> ChartItems
        {

            get
            {

                return Items;

            }

        }// Entries of the chart that is shown.

        public int OthersIndex
        {

            get
            {

                return OthersPosition;

            }

        }// Position of the "others" slice of a pie, or -1.

        public string ChartTitle
        {

            get
            {

                return Localizer.GetText("DetailedStats.ChartTitle."+Kind, StatisticLabels.Count==0 ? string.Empty : StatisticLabels[StatisticIndex]);

            }

        }// Title above the chart.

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

        }// "Loading", "No game", an error, or empty when a chart is shown.

        private void SetOpenedLoaded()
        {

            if(Navigation.Current==ScreenId.DetailedStats)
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
            SetChartBuilt();

        }// Reads the lines for the chosen period, refreshes the player and champion lists, and draws the chart.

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

        private void SetChartBuilt()
        {

            StatsFilter FilterValue=Filter.GetFilter();
            StatDefinition Statistic=StatCatalog.GetAll()[StatisticIndex];
            List<ChartItem> Built=new List<ChartItem>();
            int Others=-1;

            if(Kind==DetailedChartKind.BarsByPlayer)
                SetPlayerBarsBuilt(Built, FilterValue, Statistic);
            else if(Kind==DetailedChartKind.BarsByChampion)
                SetChampionBarsBuilt(Built, FilterValue, Statistic);
            else if(Kind==DetailedChartKind.LineOverTime)
                SetLineBuilt(Built, FilterValue, Statistic);
            else
                Others=SetPieBuilt(Built, FilterValue);

            Items=Built;
            OthersPosition=Others;
            Status=Built.Count==0 ? Localizer.GetText("GlobalStats.Empty") : string.Empty;
            RaisePropertyChanged(nameof(ChartItems));
            RaisePropertyChanged(nameof(OthersIndex));
            RaisePropertyChanged(nameof(Kind));
            RaisePropertyChanged(nameof(IsBarChart));
            RaisePropertyChanged(nameof(IsLineChart));
            RaisePropertyChanged(nameof(IsPieChart));
            RaisePropertyChanged(nameof(IsStatisticChosen));
            RaisePropertyChanged(nameof(ChartTitle));

        }// Computes the entries of the chosen chart for the current filter.

        private void SetPlayerBarsBuilt(List<ChartItem> Built, StatsFilter FilterValue, StatDefinition Statistic)
        {

            IReadOnlyDictionary<string, string> Names=GetMemberNames();
            List<KeyValuePair<string, AggregateStats>> Totals=new List<KeyValuePair<string, AggregateStats>>(Aggregator.GetAggregatesByPlayer(Lines, FilterValue));

            SetBarsFilled(Built, Totals, Statistic, Key=>PlayerNameFormatter.GetText(Key, Names));

        }// One bar per player, the biggest value first.

        private void SetChampionBarsBuilt(List<ChartItem> Built, StatsFilter FilterValue, StatDefinition Statistic)
        {

            List<KeyValuePair<string, AggregateStats>> Totals=new List<KeyValuePair<string, AggregateStats>>(Aggregator.GetAggregatesByChampion(Lines, FilterValue));

            // Only the most played champions are kept: a bar for a champion played once would say nothing.
            Totals.Sort((Left, Right)=>Left.Value.Games!=Right.Value.Games ? Right.Value.Games.CompareTo(Left.Value.Games) : string.CompareOrdinal(Left.Key, Right.Key));

            if(Totals.Count>MaxChampionBars)
                Totals.RemoveRange(MaxChampionBars, Totals.Count-MaxChampionBars);

            SetBarsFilled(Built, Totals, Statistic, Key=>ChampionNameProvider.GetDisplayName(Key));

        }// One bar per champion among the most played ones, the biggest value first.

        private void SetBarsFilled(List<ChartItem> Built, List<KeyValuePair<string, AggregateStats>> Totals, StatDefinition Statistic, Func<string, string> GetName)
        {

            Totals.Sort((Left, Right)=>GetBarComparison(Left, Right, Statistic, GetName));

            for(int Index=0; Index<Totals.Count; Index++)
            {

                double Value=Statistic.GetValue(Totals[Index].Value);
                string Label=GetName(Totals[Index].Key)+" ("+Totals[Index].Value.Games.ToString(CultureInfo.GetCultureInfo(Localizer.Language))+")";

                Built.Add(new ChartItem(Label, Value, StatTextFormatter.GetText(Value, Statistic.Format, Localizer.Language)));

            }

        }// Sorts the totals by value and writes each one as a bar; the number of games is given next to the name.

        private static int GetBarComparison(KeyValuePair<string, AggregateStats> Left, KeyValuePair<string, AggregateStats> Right, StatDefinition Statistic, Func<string, string> GetName)
        {

            int Result=Statistic.GetValue(Right.Value).CompareTo(Statistic.GetValue(Left.Value));

            // Equal values: alphabetical order, so that the chart does not jump around.
            return Result!=0 ? Result : string.Compare(GetName(Left.Key), GetName(Right.Key), StringComparison.OrdinalIgnoreCase);

        }// Order of two bars: the biggest value first.

        private void SetLineBuilt(List<ChartItem> Built, StatsFilter FilterValue, StatDefinition Statistic)
        {

            IReadOnlyList<TimePoint> Points=TimeSeries.GetPointsByWeek(Lines, FilterValue, Statistic, Zone);
            string Pattern=Localizer.Language=="fr" ? "dd/MM/yy" : "MM/dd/yy";
            CultureInfo Culture=CultureInfo.GetCultureInfo(Localizer.Language);

            for(int Index=0; Index<Points.Count; Index++)
                Built.Add(new ChartItem(Points[Index].WeekStart.ToString(Pattern, Culture), Points[Index].Value, StatTextFormatter.GetText(Points[Index].Value, Statistic.Format, Localizer.Language)));

        }// One point per week that has games, labelled with the Monday of the week.

        private int SetPieBuilt(List<ChartItem> Built, StatsFilter FilterValue)
        {

            IReadOnlyList<ShareSlice> Slices;

            if(Kind==DetailedChartKind.PieByChampion)
                Slices=Shares.GetSharesByChampion(Lines, FilterValue, MaxPieSlices);
            else
                Slices=Shares.GetSharesByPlayer(Lines, FilterValue, MaxPieSlices);

            IReadOnlyDictionary<string, string> Names=GetMemberNames();
            CultureInfo Culture=CultureInfo.GetCultureInfo(Localizer.Language);
            long Total=0;
            int Others=-1;

            for(int Index=0; Index<Slices.Count; Index++)
                Total+=Slices[Index].Games;

            for(int Index=0; Index<Slices.Count; Index++)
            {

                ShareSlice Slice=Slices[Index];
                string Name;

                if(Slice.IsOthers)
                {

                    Name=Localizer.GetText("DetailedStats.Others");
                    Others=Index;

                }
                else
                    Name=Kind==DetailedChartKind.PieByPlayer ? PlayerNameFormatter.GetText(Slice.Key, Names) : ChampionNameProvider.GetDisplayName(Slice.Key);

                string Text=Slice.Games.ToString("N0", Culture)+" – "+StatTextFormatter.GetText((double)Slice.Games/Total, StatFormat.Percentage, Localizer.Language);

                Built.Add(new ChartItem(Name, Slice.Games, Text));

            }

            return Others;

        }// Share of the games per champion or per player; returns the position of the "others" slice, or -1.

        private void SetChoicesBuilt()
        {

            IReadOnlyList<StatDefinition> Definitions=StatCatalog.GetAll();
            List<string> Statistics=new List<string>();
            List<string> Kinds=new List<string>();

            for(int Index=0; Index<Definitions.Count; Index++)
                Statistics.Add(Localizer.GetText(Definitions[Index].LabelKey));

            for(int Index=0; Index<ChartKinds.Length; Index++)
                Kinds.Add(Localizer.GetText("DetailedStats.Kind."+ChartKinds[Index]));

            StatisticLabels=Statistics;
            KindLabels=Kinds;

        }// Builds the two lists in the current language.

        private void SetTextsRefreshed()
        {

            SetChoicesBuilt();
            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(ExportLabel));
            RaisePropertyChanged(nameof(StatisticLabel));
            RaisePropertyChanged(nameof(KindLabel));
            RaisePropertyChanged(nameof(StatisticChoices));
            RaisePropertyChanged(nameof(KindChoices));
            RaisePropertyChanged(nameof(SelectedStatisticIndex));
            RaisePropertyChanged(nameof(SelectedKindIndex));
            SetChartBuilt();

        }// Language change: the lists, the captions and the chart texts are written again.

    }

}
