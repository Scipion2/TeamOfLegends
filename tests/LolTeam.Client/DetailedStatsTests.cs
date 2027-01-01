// Tests of the detailed statistics screen: the entries of each chart, the choice of statistic and chart type, filters and languages.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LolTeam.Client.Charts;
using LolTeam.Client.Services;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.ViewModels;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Catalog;
using LolTeam.Stats.Model;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class DetailedStatsTests
    {

        // Monday 1 March 2027.
        private static readonly DateTimeOffset Start=new DateTimeOffset(2027, 3, 1, 18, 0, 0, TimeSpan.Zero);

        private readonly Localizer Localizer=new Localizer();
        private readonly NavigationService Navigation=new NavigationService();
        private readonly FakeStatsSource Source=new FakeStatsSource();
        private readonly Dictionary<string, string> Names=new Dictionary<string, string> { { "p1", "Anna#EUW" }, { "p2", "Bob#EUW" } };
        private readonly StatsFilterViewModel Filter;
        private readonly DetailedStatsViewModel Screen;

        public DetailedStatsTests()
        {

            Localizer.SetLanguage("en");
            Filter=new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc);
            Screen=new DetailedStatsViewModel(Source, ()=>Names, Filter, Navigation, Localizer, TimeZoneInfo.Utc);

            // Anna: a win and a loss, a week apart. Bob: one win, in the first week.
            Source.Lines.Add(GetLine("M1", "p1", 0, true, "Ahri"));
            Source.Lines.Add(GetLine("M2", "p1", 8, false, "Ahri"));
            Source.Lines.Add(GetLine("M3", "p2", 2, true, "Garen"));

        }// A screen on three lines of two players.

        private static PlayerGameLine GetLine(string MatchId, string Puuid, int Day, bool Win, string Champion)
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
                Kills=5,
                Deaths=1,
                Assists=5,
                TeamKills=20,
                TeamGold=60000,
                TeamDamage=90000,

            };

        }// A line with round figures.

        private async Task SetLoadedAsync()
        {

            await ((AsyncRelayCommand)Screen.LoadCommand).RunAsync();

        }// Reads the source and draws the chart.

        private static int GetStatisticIndex(string Id)
        {

            IReadOnlyList<StatDefinition> All=StatCatalog.GetAll();

            for(int Index=0; Index<All.Count; Index++)
            {

                if(All[Index].Id==Id)
                    return Index;

            }

            return -1;

        }// Position of a statistic in the list shown to the user.

        [Fact]
        public async Task StartsWithBarsPerPlayerOnTheGamesCount()
        {

            await SetLoadedAsync();

            Assert.Equal(DetailedChartKind.BarsByPlayer, Screen.Kind);
            Assert.True(Screen.IsBarChart);
            Assert.False(Screen.IsLineChart);
            Assert.False(Screen.IsPieChart);
            Assert.Equal(2, Screen.ChartItems.Count);
            Assert.Equal("Anna#EUW (2)", Screen.ChartItems[0].Label);
            Assert.Equal(2, Screen.ChartItems[0].Value);
            Assert.Equal("Bob#EUW (1)", Screen.ChartItems[1].Label);
            Assert.Equal(string.Empty, Screen.Status);

        }// Anna has two games, Bob one.

        [Fact]
        public async Task ChoosingAStatisticChangesTheBars()
        {

            await SetLoadedAsync();
            Screen.SelectedStatisticIndex=GetStatisticIndex("winRate");

            Assert.Equal("Bob#EUW (1)", Screen.ChartItems[0].Label);
            Assert.Equal("100.0 %", Screen.ChartItems[0].ValueText);
            Assert.Equal("50.0 %", Screen.ChartItems[1].ValueText);

        }// Bob won his only game, Anna won one of two.

        [Fact]
        public async Task BarsPerChampionShowTheChampionsWithTheirGames()
        {

            await SetLoadedAsync();
            Screen.SelectedKindIndex=(int)DetailedChartKind.BarsByChampion;

            Assert.Equal(2, Screen.ChartItems.Count);
            Assert.Equal("Ahri (2)", Screen.ChartItems[0].Label);
            Assert.Equal("Garen (1)", Screen.ChartItems[1].Label);

        }// The champion name is the one stored in the lines.

        [Fact]
        public async Task TheLineHasOnePointPerWeekWithGames()
        {

            await SetLoadedAsync();
            Screen.SelectedKindIndex=(int)DetailedChartKind.LineOverTime;

            Assert.True(Screen.IsLineChart);
            Assert.Equal(2, Screen.ChartItems.Count);
            Assert.Equal("03/01/27", Screen.ChartItems[0].Label);
            Assert.Equal("03/08/27", Screen.ChartItems[1].Label);
            Assert.Equal(2, Screen.ChartItems[0].Value);
            Assert.Equal(1, Screen.ChartItems[1].Value);

        }// First week: M1 and M3. Second week: M2 (1 March 2027 is a Monday).

        [Fact]
        public async Task ThePieShowsTheSharesOfGamesAndHidesTheStatisticList()
        {

            await SetLoadedAsync();
            Screen.SelectedKindIndex=(int)DetailedChartKind.PieByChampion;

            Assert.True(Screen.IsPieChart);
            Assert.False(Screen.IsStatisticChosen);
            Assert.Equal(2, Screen.ChartItems.Count);
            Assert.Equal("Ahri", Screen.ChartItems[0].Label);
            Assert.Equal("2 – 66.7 %", Screen.ChartItems[0].ValueText);
            Assert.Equal(-1, Screen.OthersIndex);

        }// Two games out of three with Ahri.

        [Fact]
        public async Task SmallSlicesAreGatheredAndTheOthersPositionIsGiven()
        {

            for(int Index=0; Index<7; Index++)
                Source.Lines.Add(GetLine("X"+Index, "p1", 3, true, "Champ"+Index));

            await SetLoadedAsync();
            Screen.SelectedKindIndex=(int)DetailedChartKind.PieByChampion;

            Assert.Equal(6, Screen.ChartItems.Count);
            Assert.Equal(5, Screen.OthersIndex);
            Assert.Equal("Others", Screen.ChartItems[5].Label);

        }// Nine champions: five slices and one "others".

        [Fact]
        public async Task ThePlayerPieUsesThePlayerNames()
        {

            await SetLoadedAsync();
            Screen.SelectedKindIndex=(int)DetailedChartKind.PieByPlayer;

            Assert.Equal("Anna#EUW", Screen.ChartItems[0].Label);

        }// Names come from the team members.

        [Fact]
        public async Task TheSharedFilterIsApplied()
        {

            await SetLoadedAsync();
            Filter.SelectedChampionIndex=1;
            Filter.ApplyCommand.Execute(null);

            Assert.Single(Screen.ChartItems);

        }// Only the first champion of the list is kept (Ahri: Anna's two games).

        [Fact]
        public async Task NoGameGivesAnEmptyChartAndAMessage()
        {

            Source.Lines.Clear();

            await SetLoadedAsync();

            Assert.Empty(Screen.ChartItems);
            Assert.Equal("No game for these criteria.", Screen.Status);

        }// Nothing to draw.

        [Fact]
        public async Task ReadingFailureIsShownInsteadOfThrowing()
        {

            Source.Failure=new System.IO.IOException("disk");

            await SetLoadedAsync();

            Assert.Contains("disk", Screen.Status);

        }// The error text is shown on the screen.

        [Fact]
        public async Task TheTextsFollowTheLanguage()
        {

            await SetLoadedAsync();
            Localizer.SetLanguage("fr");

            Assert.Equal("Type de graphique", Screen.KindLabel);
            Assert.Equal("Barres : une par joueur", Screen.KindChoices[0]);
            Assert.Equal("Anna#EUW (2)", Screen.ChartItems[0].Label);
            Assert.Contains("par joueur", Screen.ChartTitle);

        }// French: captions, lists and the chart title change.

        [Fact]
        public void OpeningTheScreenReadsTheSourceAndOtherScreensDoNot()
        {

            Navigation.SetCurrent(ScreenId.TeamSettings);

            Assert.Empty(Source.Calls);

            Navigation.SetCurrent(ScreenId.DetailedStats);

            Assert.Single(Source.Calls);
            Assert.Equal(2, Screen.ChartItems.Count);

        }// Opening the screen loads the data and draws the chart.

        [Fact]
        public void ACustomChartItemKeepsItsTexts()
        {

            ChartItem Item=new ChartItem("A", 1.5, "1.50");

            Assert.Equal("A", Item.Label);
            Assert.Equal("1.50", Item.ValueText);

        }// A chart entry is a simple record.

    }

}
