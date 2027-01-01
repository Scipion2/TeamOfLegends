// Tests of the global statistics screen: cards, player table, sorting, filters and languages.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LolTeam.Client.Services;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.ViewModels;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Model;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class GlobalStatsTests
    {

        private static readonly DateTimeOffset Start=new DateTimeOffset(2027, 3, 1, 18, 0, 0, TimeSpan.Zero);

        private readonly Localizer Localizer=new Localizer();
        private readonly NavigationService Navigation=new NavigationService();
        private readonly FakeStatsSource Source=new FakeStatsSource();
        private readonly Dictionary<string, string> Names=new Dictionary<string, string> { { "p1", "Anna#EUW" }, { "p2", "Bob#EUW" } };
        private readonly StatsFilterViewModel Filter;
        private readonly GlobalStatsViewModel Screen;

        public GlobalStatsTests()
        {

            Filter=new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc);
            Screen=new GlobalStatsViewModel(Source, ()=>Names, Filter, Navigation, Localizer);

            // Anna: 2 games (a win and a loss). Bob: 1 win with no death.
            Source.Lines.Add(GetLine("M1", "p1", 0, true, 8, 2, 10, "Ahri"));
            Source.Lines.Add(GetLine("M2", "p1", 1, false, 2, 4, 6, "Ahri"));
            Source.Lines.Add(GetLine("M3", "p2", 2, true, 4, 0, 6, "Garen"));

        }// A screen on three lines of two players.

        private static PlayerGameLine GetLine(string MatchId, string Puuid, int Day, bool Win, int Kills, int Deaths, int Assists, string Champion)
        {

            return new PlayerGameLine
            {

                MatchId=MatchId,
                Puuid=Puuid,
                GameStart=Start.AddDays(Day),
                QueueKind=QueueKind.Flex,
                Position=GamePosition.Middle,
                ChampionName=Champion,
                Win=Win,
                DurationSeconds=1800,
                Kills=Kills,
                Deaths=Deaths,
                Assists=Assists,
                CreepScore=180,
                DamageToChampions=18000,
                VisionScore=30,
                TeamKills=30,
                TeamGold=60000,
                TeamDamage=90000,

            };

        }// A line with round figures.

        private async Task SetLoadedAsync()
        {

            await ((AsyncRelayCommand)Screen.LoadCommand).RunAsync();

        }// Reads the source and shows the numbers.

        [Fact]
        public async Task CardsSummarizeTheWholeTeam()
        {

            await SetLoadedAsync();

            Assert.Equal(4, Screen.Cards.Count);
            Assert.Equal("Parties", Screen.Cards[0].Label);
            Assert.Equal("3", Screen.Cards[0].Value);
            Assert.Equal("2 victoires, 1 défaites", Screen.Cards[0].Detail);
            Assert.Equal("66,7 %", Screen.Cards[1].Value);
            Assert.StartsWith("Intervalle à 95 % : ", Screen.Cards[1].Detail, StringComparison.Ordinal);
            Assert.Equal("Sbires par minute", Screen.Cards[3].Label);
            Assert.Equal("6,00", Screen.Cards[3].Value);
            Assert.Equal(string.Empty, Screen.Status);

        }// Kda: (14 kills + 22 assists) / 6 deaths = 6.00 ; CS: 180 in 30 minutes = 6.00 per minute.

        [Fact]
        public async Task TableHasOneRowPerPlayerSortedByGamesFirst()
        {

            await SetLoadedAsync();

            Assert.Equal(2, Screen.Rows.Count);
            Assert.Equal("Anna#EUW", Screen.Rows[0].Name);
            Assert.Equal("2", Screen.Rows[0].Cells[0]);
            Assert.Equal("50,0 %", Screen.Rows[0].Cells[1]);
            Assert.Equal("4,33", Screen.Rows[0].Cells[2]);
            Assert.Equal("Bob#EUW", Screen.Rows[1].Name);
            Assert.Equal("10,00", Screen.Rows[1].Cells[2]);
            Assert.Equal(8, Screen.Columns.Count);
            Assert.Equal("Joueur", Screen.Columns[0].Label);
            Assert.Equal("Parties ▼", Screen.Columns[1].Header);

        }// Anna: (10 + 16) / 6 = 4.33. Bob has no death: kills + assists = 10.

        [Fact]
        public async Task ClickingAColumnSortsByItThenReversesTheOrder()
        {

            await SetLoadedAsync();

            Screen.Columns[3].SortCommand.Execute(null);

            Assert.Equal("kda", Screen.SortColumnId);
            Assert.True(Screen.IsSortDescending);
            Assert.Equal("Bob#EUW", Screen.Rows[0].Name);
            Assert.Equal("KDA ▼", Screen.Columns[3].Header);
            Assert.Equal("Parties", Screen.Columns[1].Header);

            Screen.Columns[3].SortCommand.Execute(null);

            Assert.False(Screen.IsSortDescending);
            Assert.Equal("Anna#EUW", Screen.Rows[0].Name);
            Assert.Equal("KDA ▲", Screen.Columns[3].Header);

        }// Numbers start with the biggest; a second click reverses.

        [Fact]
        public async Task NameColumnStartsAlphabetical()
        {

            await SetLoadedAsync();

            Screen.Columns[0].SortCommand.Execute(null);

            Assert.Equal("name", Screen.SortColumnId);
            Assert.False(Screen.IsSortDescending);
            Assert.Equal("Anna#EUW", Screen.Rows[0].Name);

            Screen.Columns[0].SortCommand.Execute(null);

            Assert.Equal("Bob#EUW", Screen.Rows[0].Name);

        }// Names start A to Z.

        [Fact]
        public async Task SortKeepsWorkingAfterApplyingAFilter()
        {

            await SetLoadedAsync();

            Screen.Columns[3].SortCommand.Execute(null);
            Filter.Queues[0].IsSelected=false;
            Filter.ApplyCommand.Execute(null);

            Assert.Equal("kda", Screen.SortColumnId);
            Assert.Equal("Bob#EUW", Screen.Rows[0].Name);

        }// The chosen order is kept.

        [Fact]
        public async Task ApplyingAFilterRecomputesWithoutReadingTheSourceAgain()
        {

            await SetLoadedAsync();

            Filter.SelectedChampionIndex=2;
            Filter.ApplyCommand.Execute(null);

            Assert.Single(Source.Calls);
            Assert.Single(Screen.Rows);
            Assert.Equal("Bob#EUW", Screen.Rows[0].Name);
            Assert.Equal("1", Screen.Cards[0].Value);

        }// Choice 2 of [all, Ahri, Garen] is Garen: only Bob's game is left.

        [Fact]
        public async Task FilterListsAreFilledFromTheGames()
        {

            await SetLoadedAsync();

            Assert.Equal(2, Filter.Players.Count);
            Assert.Equal("Anna#EUW", Filter.Players[0].Label);
            Assert.Equal(new List<string> { "Tous les champions", "Ahri", "Garen" }, Filter.ChampionChoices);

        }// Players sorted by name, champions by name.

        [Fact]
        public async Task ThePeriodIsPassedToTheSourceWhenLoading()
        {

            Filter.FromDate=new DateTime(2027, 3, 2);
            Filter.ToDate=new DateTime(2027, 3, 3);

            await SetLoadedAsync();

            Assert.Equal(new DateTimeOffset(2027, 3, 2, 0, 0, 0, TimeSpan.Zero), Source.Calls[0].First);
            Assert.Equal(new DateTimeOffset(2027, 3, 3, 23, 59, 59, TimeSpan.Zero), Source.Calls[0].Last);
            Assert.Equal("2", Screen.Cards[0].Value);

        }// Games are on March 1st, 2nd and 3rd at 18:00: the 2nd and the 3rd are inside (the last day is included up to 23:59:59), the 1st is out.

        [Fact]
        public async Task NoGameShowsAMessageAndNoNumbers()
        {

            Source.Lines.Clear();

            await SetLoadedAsync();

            Assert.Equal("Aucune partie pour ces critères.", Screen.Status);
            Assert.Empty(Screen.Cards);
            Assert.Empty(Screen.Rows);

        }// Nothing collected yet.

        [Fact]
        public async Task FilterThatKeepsNothingShowsTheMessageToo()
        {

            await SetLoadedAsync();

            Filter.Positions[0].IsSelected=false;
            Filter.Positions[1].IsSelected=false;
            Filter.Positions[2].IsSelected=false;
            Filter.ApplyCommand.Execute(null);

            Assert.Equal("Aucune partie pour ces critères.", Screen.Status);
            Assert.Empty(Screen.Rows);

        }// Every position except Bottom and Support: nobody played them.

        [Fact]
        public async Task DatabaseErrorIsShownNotThrown()
        {

            Source.Failure=new SqliteException("database is locked", 5);

            await SetLoadedAsync();

            Assert.StartsWith("Lecture impossible : ", Screen.Status, StringComparison.Ordinal);
            Assert.Contains("database is locked", Screen.Status, StringComparison.Ordinal);

        }// The screen stays usable.

        [Fact]
        public async Task UnknownPlayersShowTheStartOfTheirIdentifier()
        {

            Names.Clear();
            Source.Lines.Add(GetLine("M4", "0123456789abcdef", 3, true, 1, 1, 1, "Zed"));

            await SetLoadedAsync();

            List<string> RowNames=new List<string>();

            for(int Index=0; Index<Screen.Rows.Count; Index++)
                RowNames.Add(Screen.Rows[Index].Name);

            Assert.Contains("01234567", RowNames);
            Assert.Contains("p1", RowNames);

        }// Not signed in: the team is unknown.

        [Fact]
        public async Task OpeningTheScreenReadsTheSourceAndOtherScreensDoNot()
        {

            Navigation.SetCurrent(ScreenId.TeamSettings);

            Assert.Empty(Source.Calls);

            Navigation.SetCurrent(ScreenId.GlobalStats);

            Assert.Single(Source.Calls);
            Assert.Equal("3", Screen.Cards[0].Value);

            Navigation.SetCurrent(ScreenId.Database);
            Navigation.SetCurrent(ScreenId.GlobalStats);

            Assert.Equal(2, Source.Calls.Count);

        }// Read again at each opening: a collection may have added games.

        [Fact]
        public async Task TextsAndNumbersFollowTheLanguage()
        {

            await SetLoadedAsync();

            Localizer.SetLanguage("en");

            Assert.Equal("Global statistics", Screen.Title);
            Assert.Equal("Player", Screen.Columns[0].Label);
            Assert.Equal("Win rate", Screen.Columns[2].Label);
            Assert.Equal("Games", Screen.Cards[0].Label);
            Assert.Equal("66.7 %", Screen.Cards[1].Value);
            Assert.Equal("2 wins, 1 losses", Screen.Cards[0].Detail);
            Assert.Equal("By player", Screen.ByPlayerTitle);

        }// Decimal point in English, comma in French.

    }

}
