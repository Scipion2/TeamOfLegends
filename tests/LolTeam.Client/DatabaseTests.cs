// Tests of the database screen: the list of games, the filters, the detail of a game with its opponents and ranks, and the language.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using LolTeam.Client.LocalData;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Stats;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.ViewModels;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Model;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class DatabaseTests
    {

        private static readonly DateTimeOffset Start=new DateTimeOffset(2027, 3, 1, 18, 0, 0, TimeSpan.Zero);

        private readonly Localizer Localizer=new Localizer();
        private readonly NavigationService Navigation=new NavigationService();
        private readonly FakeStatsSource Source=new FakeStatsSource();
        private readonly Dictionary<string, string> Names=new Dictionary<string, string> { { "p1", "Anna#EUW" }, { "p2", "Bob#EUW" } };
        private readonly StatsFilterViewModel Filter;
        private readonly DatabaseViewModel Screen;

        public DatabaseTests()
        {

            Filter=new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc);
            Screen=new DatabaseViewModel(Source, ()=>Names, Filter, Navigation, Localizer, TimeZoneInfo.Utc);

            // Game M1 (day 0, Flex, win, 30 minutes): Anna in the middle, Bob on top. Game M2 (day 2, Clash, loss, 25:07): Anna only.
            Source.Lines.Add(GetLine("M1", "p1", 0, QueueKind.Flex, GamePosition.Middle, "Ahri", true, 1800, 8, 2, 10));
            Source.Lines.Add(GetLine("M1", "p2", 0, QueueKind.Flex, GamePosition.Top, "Garen", true, 1800, 4, 0, 6));
            Source.Lines.Add(GetLine("M2", "p1", 2, QueueKind.Clash, GamePosition.Middle, "Lux", false, 1507, 1, 7, 3));
            Source.Opponents["M1"]=new List<StoredOpponent>
            {

                new StoredOpponent(0, GamePosition.Top, "Darius", new StoredRank(RankTier.Gold, 2, 45, new DateTimeOffset(2027, 3, 2, 10, 0, 0, TimeSpan.Zero))),
                new StoredOpponent(1, GamePosition.Middle, "Zed", new StoredRank(RankTier.Master, 0, 234, new DateTimeOffset(2027, 3, 2, 10, 0, 0, TimeSpan.Zero))),
                new StoredOpponent(2, GamePosition.Bottom, "Jinx", new StoredRank(RankTier.Unranked, 0, 0, new DateTimeOffset(2027, 3, 2, 10, 0, 0, TimeSpan.Zero))),
                new StoredOpponent(3, GamePosition.Utility, "Thresh", null),

            };

        }// A screen on two games; only the first has opponents.

        private static PlayerGameLine GetLine(string MatchId, string Puuid, int Day, QueueKind Queue, GamePosition Position, string Champion, bool Win, long Duration, int Kills, int Deaths, int Assists)
        {

            return new PlayerGameLine
            {

                MatchId=MatchId,
                Puuid=Puuid,
                GameStart=Start.AddDays(Day),
                QueueKind=Queue,
                Position=Position,
                ChampionName=Champion,
                Win=Win,
                DurationSeconds=Duration,
                Kills=Kills,
                Deaths=Deaths,
                Assists=Assists,

            };

        }// A line with the few fields the screen shows.

        private async Task SetLoadedAsync()
        {

            await ((AsyncRelayCommand)Screen.LoadCommand).RunAsync();

        }// Reads the source and lists the games.

        [Fact]
        public async Task GamesAreListedNewestFirstWithTheirTexts()
        {

            await SetLoadedAsync();

            Assert.Equal(2, Screen.Games.Count);
            Assert.Equal("M2", Screen.Games[0].MatchId);
            Assert.Equal("2027-03-03 18:00", Screen.Games[0].DateText);
            Assert.Equal("Clash", Screen.Games[0].QueueText);
            Assert.Equal("Défaite", Screen.Games[0].ResultText);
            Assert.False(Screen.Games[0].IsWin);
            Assert.Equal("25:07", Screen.Games[0].DurationText);
            Assert.Equal("Lux", Screen.Games[0].ChampionsText);
            Assert.Equal("Classée flexible", Screen.Games[1].QueueText);
            Assert.Equal("Victoire", Screen.Games[1].ResultText);
            Assert.True(Screen.Games[1].IsWin);
            Assert.Equal("30:00", Screen.Games[1].DurationText);
            Assert.Equal("Garen, Ahri", Screen.Games[1].ChampionsText);
            Assert.Equal("2 parties", Screen.Status);

        }// Champions follow the lineup (top before middle); 1507 seconds is 25:07.

        [Fact]
        public async Task EmptyDatabaseSaysSo()
        {

            Source.Lines.Clear();

            await SetLoadedAsync();

            Assert.Empty(Screen.Games);
            Assert.Equal("Aucune partie pour ces critères.", Screen.Status);

        }// No game, a clear message.

        [Fact]
        public async Task FiltersChangeTheListWhenApplied()
        {

            await SetLoadedAsync();

            Filter.SelectedChampionIndex=new List<string>(Filter.ChampionChoices).IndexOf("Lux");
            Filter.ApplyCommand.Execute(null);

            Assert.Single(Screen.Games);
            Assert.Equal("M2", Screen.Games[0].MatchId);
            Assert.Equal("1 parties", Screen.Status);

        }// The champion filter keeps only game M2; the filter lists were filled by the load.

        [Fact]
        public async Task ReadErrorIsShownInsteadOfThrown()
        {

            Source.Failure=new IOException("disk gone");

            await SetLoadedAsync();

            Assert.Equal("Lecture de la base impossible : disk gone", Screen.Status);

        }// A broken file does not close the application.

        [Fact]
        public async Task ChoosingAGameOpensItsDetailWithOurTeamAndTheOpponents()
        {

            await SetLoadedAsync();

            Screen.SelectedGame=Screen.Games[1];

            Assert.True(Screen.IsDetailOpen);
            Assert.False(Screen.IsListOpen);
            Assert.NotNull(Screen.Detail);
            Assert.Equal("Partie du 2027-03-01 18:00", Screen.Detail.Title);
            Assert.Equal("Classée flexible - Victoire - 30:00", Screen.Detail.Summary);
            Assert.Equal(2, Screen.Detail.Team.Count);
            Assert.Equal("Bob#EUW", Screen.Detail.Team[0].PlayerText);
            Assert.Equal("Haut", Screen.Detail.Team[0].PositionText);
            Assert.Equal("Garen", Screen.Detail.Team[0].ChampionText);
            Assert.Equal("4 / 0 / 6", Screen.Detail.Team[0].ResultText);
            Assert.Equal("Anna#EUW", Screen.Detail.Team[1].PlayerText);
            Assert.Equal(4, Screen.Detail.OpponentRows.Count);
            Assert.Equal(string.Empty, Screen.Detail.NoOpponentsText);
            Assert.Equal(new List<string> { "M1" }, Source.OpponentCalls);

        }// Names come from the team; positions and champions from the lines.

        [Fact]
        public async Task OpponentsShowChampionAndReadableRank()
        {

            await SetLoadedAsync();

            Screen.SelectedGame=Screen.Games[1];

            IReadOnlyList<GameDetailRowViewModel> Rows=Screen.Detail!.OpponentRows;

            Assert.Equal("Haut", Rows[0].PositionText);
            Assert.Equal("Darius", Rows[0].ChampionText);
            Assert.Equal("Or II - 45 LP", Rows[0].ResultText);
            Assert.Equal("2027-03-02", Rows[0].NoteText);
            Assert.Equal("Maître - 234 LP", Rows[1].ResultText);
            Assert.Equal("Non classé", Rows[2].ResultText);
            Assert.Equal("Rang inconnu", Rows[3].ResultText);
            Assert.Equal(string.Empty, Rows[3].NoteText);

        }// Unranked players and rank never read are told apart; no opponent name is ever shown.

        [Fact]
        public async Task GameWithoutOpponentsExplainsWhy()
        {

            await SetLoadedAsync();

            Screen.SelectedGame=Screen.Games[0];

            Assert.NotNull(Screen.Detail);
            Assert.Empty(Screen.Detail.OpponentRows);
            Assert.StartsWith("Aucun adversaire enregistré", Screen.Detail.NoOpponentsText, StringComparison.Ordinal);

        }// A game of M2 has no opponent: the screen says so instead of showing an empty table.

        [Fact]
        public async Task SubstituteIsMarked()
        {

            Source.Lines.Add(GetLine("M3", "p2", 3, QueueKind.Flex, GamePosition.Top, "Sion", true, 1700, 1, 1, 1) with { IsSubstitute=true });

            await SetLoadedAsync();

            Screen.SelectedGame=Screen.Games[0];

            Assert.Equal("remplaçant", Screen.Detail!.Team[0].NoteText);

        }// A substitute of the team is marked in the detail.

        [Fact]
        public async Task BackClosesTheDetailAndTheSameGameCanBeOpenedAgain()
        {

            await SetLoadedAsync();

            Screen.SelectedGame=Screen.Games[1];
            Screen.BackCommand.Execute(null);

            Assert.False(Screen.IsDetailOpen);
            Assert.True(Screen.IsListOpen);
            Assert.Null(Screen.Detail);
            Assert.Null(Screen.SelectedGame);

            Screen.SelectedGame=Screen.Games[1];

            Assert.True(Screen.IsDetailOpen);

        }// Going back unselects the row, so that clicking it again works.

        [Fact]
        public async Task ApplyingAFilterClosesTheDetail()
        {

            await SetLoadedAsync();

            Screen.SelectedGame=Screen.Games[1];
            Filter.ApplyCommand.Execute(null);

            Assert.False(Screen.IsDetailOpen);

        }// The game shown may be gone after a new filter: the list comes back.

        [Fact]
        public async Task OpponentReadErrorIsShown()
        {

            await SetLoadedAsync();

            Source.Failure=new IOException("locked");
            Screen.SelectedGame=Screen.Games[1];

            Assert.False(Screen.IsDetailOpen);
            Assert.Equal("Lecture du détail impossible : locked", Screen.Status);

        }// The list stays, with a message.

        [Fact]
        public async Task LanguageChangeRewritesRowsAndDetail()
        {

            await SetLoadedAsync();

            Screen.SelectedGame=Screen.Games[1];
            Localizer.SetLanguage("en");

            Assert.Equal("Victory", Screen.Games[1].ResultText);
            Assert.Equal("2 games", Screen.Status);
            Assert.Equal("Our team", Screen.Detail!.TeamTitle);
            Assert.Equal("Gold II - 45 LP", Screen.Detail.OpponentRows[0].ResultText);
            Assert.Equal("Back to the list", Screen.BackLabel);

            Localizer.SetLanguage("fr");

        }// The list, the detail and the ranks follow the language.

        [Fact]
        public void ScreenReadsTheDatabaseWhenItIsOpened()
        {

            Navigation.SetCurrent(ScreenId.Database);

            // The fake source answers at once, so the reading is already over.
            Assert.Single(Source.Calls);
            Assert.Equal(2, Screen.Games.Count);

        }// Opening the screen reads the database again (a collection may have added games).

        [Theory]
        [InlineData(RankTier.Iron, 4, 0, "Fer IV - 0 LP")]
        [InlineData(RankTier.Emerald, 1, 99, "Émeraude I - 99 LP")]
        [InlineData(RankTier.Grandmaster, 0, 512, "Grand maître - 512 LP")]
        [InlineData(RankTier.Challenger, 0, 1024, "Challenger - 1024 LP")]
        [InlineData(RankTier.Gold, 0, 10, "Or - 10 LP")]
        public void RankTextCoversEveryTierAndOddDivisions(RankTier Tier, int Division, int Points, string Expected)
        {

            StoredRank Rank=new StoredRank(Tier, Division, Points, Start);

            Assert.Equal(Expected, RankTextFormatter.GetText(Rank, Localizer));

        }// Divisions I to IV, no division from Master up, and a missing division does not crash.

        [Theory]
        [InlineData(0, "0:00")]
        [InlineData(59, "0:59")]
        [InlineData(61, "1:01")]
        [InlineData(3725, "62:05")]
        public void DurationIsMinutesAndSeconds(long Seconds, string Expected)
        {

            Assert.Equal(Expected, GameRowTextBuilder.GetDurationText(Seconds));

        }// Long games keep counting minutes, seconds have two digits.

    }

}
