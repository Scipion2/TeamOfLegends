// Database screen: the list of the stored games under the shared filters, and the detail of one game (read only).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using LolTeam.Client.LocalData;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Champions;
using LolTeam.Client.Services.Stats;
using LolTeam.Stats.Aggregation;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;
using Microsoft.Data.Sqlite;

namespace LolTeam.Client.ViewModels
{

    public sealed class DatabaseViewModel : ViewModelBase
    {

        private readonly IStatsSource Source;
        private readonly Func<IReadOnlyDictionary<string, string>> GetMemberNames;
        private readonly INavigationService Navigation;
        private readonly ILocalizer Localizer;
        private readonly IChampionNames ChampionNameProvider;
        private readonly TimeZoneInfo Zone;
        private readonly StatsGames GamesBuilder=new StatsGames();
        private IReadOnlyList<PlayerGameLine> Lines=new List<PlayerGameLine>();
        private IReadOnlyList<GameSummary> Summaries=new List<GameSummary>();
        private IReadOnlyList<GameRowViewModel> RowList=new List<GameRowViewModel>();
        private GameRowViewModel? Selected;
        private GameSummary? DetailGame;
        private IReadOnlyList<StoredOpponent> DetailOpponents=new List<StoredOpponent>();
        private GameDetailViewModel? DetailValue;
        private int DetailRequest;
        private string StatusText=string.Empty;

        public DatabaseViewModel(IStatsSource Source, Func<IReadOnlyDictionary<string, string>> GetMemberNames, StatsFilterViewModel Filter, INavigationService Navigation, ILocalizer Localizer, TimeZoneInfo? Zone=null, IChampionNames? ChampionNameProvider=null)
        {

            this.ChampionNameProvider=ChampionNameProvider??new ChampionNames(Localizer);
            this.Source=Source;
            this.GetMemberNames=GetMemberNames;
            this.Filter=Filter;
            this.Navigation=Navigation;
            this.Localizer=Localizer;
            this.Zone=Zone??TimeZoneInfo.Local;

            LoadCommand=new AsyncRelayCommand(SetLoadedAsync);
            BackCommand=new RelayCommand(SetDetailClosed);
            Filter.Applied+=(Sender, Arguments)=>SetDisplayed();
            Navigation.CurrentChanged+=(Sender, Arguments)=>SetOpenedLoaded();
            Localizer.LanguageChanged+=(Sender, Arguments)=>SetTextsRefreshed();

        }// The data source, the names of the team members, the shared filters, and what to follow.

        public StatsFilterViewModel Filter { get; }

        public ICommand LoadCommand { get; }

        public ICommand BackCommand { get; }

        public IReadOnlyList<GameRowViewModel> Games
        {

            get
            {

                return RowList;

            }

        }// One row per game, newest first.

        public GameRowViewModel? SelectedGame
        {

            get
            {

                return Selected;

            }

            set
            {

                if(!SetField(ref Selected, value))
                    return;

                if(value is not null)
                    SetDetailRequested(value);

            }

        }// The row the user clicked; choosing a row opens the detail of the game.

        public GameDetailViewModel? Detail
        {

            get
            {

                return DetailValue;

            }

        }// The detail shown instead of the list, or null while the list is shown.

        public bool IsDetailOpen
        {

            get
            {

                return DetailValue is not null;

            }

        }// True when the detail of a game replaces the list.

        public bool IsListOpen
        {

            get
            {

                return DetailValue is null;

            }

        }// True when the list is shown.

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

        }// "Loading", "No game", an error, or the number of games.

        public string Title
        {

            get
            {

                return Localizer.GetText("Menu.Database");

            }

        }// Title of the screen.

        public string BackLabel
        {

            get
            {

                return Localizer.GetText("Database.Back");

            }

        }// Text of the button that closes the detail.

        public string DateHeader
        {

            get
            {

                return Localizer.GetText("Database.ColDate");

            }

        }// Header of the date column.

        public string QueueHeader
        {

            get
            {

                return Localizer.GetText("Database.ColQueue");

            }

        }// Header of the queue column.

        public string ResultHeader
        {

            get
            {

                return Localizer.GetText("Database.ColResult");

            }

        }// Header of the result column.

        public string DurationHeader
        {

            get
            {

                return Localizer.GetText("Database.ColDuration");

            }

        }// Header of the length column.

        public string ChampionsHeader
        {

            get
            {

                return Localizer.GetText("Database.ColChampions");

            }

        }// Header of the champions column.

        private void SetOpenedLoaded()
        {

            if(Navigation.Current==ScreenId.Database)
                LoadCommand.Execute(null);

        }// Reads the database each time the screen is opened (a collection may have added games).

        private async Task SetLoadedAsync(CancellationToken CancelToken)
        {

            Status=Localizer.GetText("Database.Loading");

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
            catch(Exception Error) when(Error is SqliteException || Error is IOException || Error is UnauthorizedAccessException)
            {

                Status=Localizer.GetText("Database.Error", Error.Message);

                return;

            }

            SetFilterListsFilled();
            SetDisplayed();

        }// Reads the lines for the chosen period, refreshes the player and champion lists, and shows the games.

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

            Summaries=GamesBuilder.GetGames(Lines, Filter.GetFilter());
            SetDetailClosed();
            SetRowsBuilt();
            Status=Summaries.Count==0 ? Localizer.GetText("Database.Empty") : Localizer.GetText("Database.Count", Summaries.Count);

        }// Lists the games that pass the filter; an open detail is closed because its game may be gone.

        private void SetRowsBuilt()
        {

            List<GameRowViewModel> Rows=new List<GameRowViewModel>();

            for(int Index=0; Index<Summaries.Count; Index++)
            {

                GameSummary Game=Summaries[Index];
                List<string> Champions=new List<string>();

                for(int LineIndex=0; LineIndex<Game.Lines.Count; LineIndex++)
                    Champions.Add(ChampionNameProvider.GetDisplayName(Game.Lines[LineIndex].ChampionName));

                Rows.Add(new GameRowViewModel(
                    Game.MatchId,
                    TimeZoneInfo.ConvertTime(Game.GameStart, Zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                    GameRowTextBuilder.GetQueueText(Game, Localizer),
                    GameRowTextBuilder.GetResultText(Game, Localizer),
                    Game.Win && !Game.IsRemake,
                    GameRowTextBuilder.GetDurationText(Game.DurationSeconds),
                    string.Join(", ", Champions)));

            }

            RowList=Rows;
            Selected=null;
            RaisePropertyChanged(nameof(Games));
            RaisePropertyChanged(nameof(SelectedGame));

        }// Rebuilds the rows from the summaries (also after a language change).

        private async void SetDetailRequested(GameRowViewModel Row)
        {

            // Each click has a number: the answer of a click that is no longer the last one is dropped.
            int Request=++DetailRequest;
            GameSummary? Game=GetSummary(Row.MatchId);

            if(Game is null)
                return;

            try
            {

                IReadOnlyList<StoredOpponent> Opponents=await Source.GetOpponentsAsync(Row.MatchId, CancellationToken.None);

                if(Request!=DetailRequest)
                    return;

                DetailGame=Game;
                DetailOpponents=Opponents;
                SetDetailBuilt();

            }
            catch(Exception Error) when(Error is SqliteException || Error is IOException || Error is UnauthorizedAccessException)
            {

                if(Request==DetailRequest)
                    Status=Localizer.GetText("Database.DetailError", Error.Message);

            }

        }// Reads the opponents of the chosen game and shows its detail.

        private GameSummary? GetSummary(string MatchId)
        {

            for(int Index=0; Index<Summaries.Count; Index++)
            {

                if(Summaries[Index].MatchId==MatchId)
                    return Summaries[Index];

            }

            return null;

        }// The summary of a game of the list, or null when the list changed in the meantime.

        private void SetDetailBuilt()
        {

            if(DetailGame is null)
                DetailValue=null;
            else
                DetailValue=new GameDetailViewModel(DetailGame, DetailOpponents, GetMemberNames(), Localizer, ChampionNameProvider, Zone);

            RaisePropertyChanged(nameof(Detail));
            RaisePropertyChanged(nameof(IsDetailOpen));
            RaisePropertyChanged(nameof(IsListOpen));

        }// Builds (or removes) the detail view model from the game and opponents kept.

        private void SetDetailClosed()
        {

            DetailRequest++;
            DetailGame=null;
            DetailOpponents=new List<StoredOpponent>();
            Selected=null;
            RaisePropertyChanged(nameof(SelectedGame));
            SetDetailBuilt();

        }// Back to the list; the row is unselected so that the same game can be opened again.

        private void SetTextsRefreshed()
        {

            SetRowsBuilt();

            Status=Summaries.Count==0 ? Localizer.GetText("Database.Empty") : Localizer.GetText("Database.Count", Summaries.Count);

            if(DetailGame is not null)
                SetDetailBuilt();

            RaisePropertyChanged(nameof(Title));
            RaisePropertyChanged(nameof(BackLabel));
            RaisePropertyChanged(nameof(DateHeader));
            RaisePropertyChanged(nameof(QueueHeader));
            RaisePropertyChanged(nameof(ResultHeader));
            RaisePropertyChanged(nameof(DurationHeader));
            RaisePropertyChanged(nameof(ChampionsHeader));

        }// Language change: the rows, the detail and every text are written again.

    }

}
