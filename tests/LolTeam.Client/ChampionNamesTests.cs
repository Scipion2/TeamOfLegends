// Tests of the champion display names: the embedded tables, the language, and the screens that show a champion (filter, charts, database).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using LolTeam.Client.LocalData;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Champions;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.ViewModels;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Model;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class ChampionNamesTests
    {

        private static readonly JsonSerializerOptions JsonOptions=new JsonSerializerOptions { PropertyNameCaseInsensitive=true };
        private static readonly DateTimeOffset Start=new DateTimeOffset(2027, 3, 1, 18, 0, 0, TimeSpan.Zero);

        private readonly Localizer Localizer=new Localizer();
        private readonly ChampionNames Names;

        public ChampionNamesTests()
        {

            Names=new ChampionNames(Localizer);

        }// A name service that follows a localizer starting in French.

        private static ChampionNameTable GetTable(string Language)
        {

            using Stream Input=typeof(ChampionNames).Assembly.GetManifestResourceStream("ChampionNames."+Language+".json")!;

            return JsonSerializer.Deserialize<ChampionNameTable>(Input, JsonOptions)!;

        }// Reads an embedded table directly, to check its content.

        private static PlayerGameLine GetLine(string MatchId, int Day, GamePosition Position, string Champion)
        {

            return new PlayerGameLine
            {

                MatchId=MatchId,
                Puuid="p1",
                GameStart=Start.AddDays(Day),
                QueueKind=QueueKind.Flex,
                Position=Position,
                ChampionName=Champion,
                Win=true,
                DurationSeconds=1800,
                Kills=5,
                Deaths=1,
                Assists=5,
                TeamKills=20,
                TeamGold=60000,
                TeamDamage=90000,

            };

        }// A line with round figures.

        [Fact]
        public void FrenchNamesAreListedAndEnglishOnesFollowTheLanguage()
        {

            Assert.Equal("Bel'Veth", Names.GetDisplayName("Belveth"));
            Assert.Equal("Maître Yi", Names.GetDisplayName("MasterYi"));
            Assert.Equal("Wukong", Names.GetDisplayName("MonkeyKing"));
            Assert.Equal("Nunu et Willump", Names.GetDisplayName("Nunu"));
            Assert.Equal("Zoé", Names.GetDisplayName("Zoe"));

            Localizer.SetLanguage("en");

            Assert.Equal("Master Yi", Names.GetDisplayName("MasterYi"));
            Assert.Equal("Nunu & Willump", Names.GetDisplayName("Nunu"));
            Assert.Equal("K'Sante", Names.GetDisplayName("KSante"));
            Assert.Equal("Wukong", Names.GetDisplayName("MonkeyKing"));
            Assert.Equal("Zoe", Names.GetDisplayName("Zoe"));

        }// The same internal name gives a different text in each language.

        [Fact]
        public void AnUnknownOrEmptyNameIsShownAsItIs()
        {

            Assert.Equal("Zaahen", Names.GetDisplayName("Zaahen"));
            Assert.Equal("Ahri", Names.GetDisplayName("Ahri"));
            Assert.Equal(string.Empty, Names.GetDisplayName(string.Empty));

        }// A champion that is not an exception (or is too new) keeps its internal name.

        [Fact]
        public void TablesListOnlyRealExceptions()
        {

            ChampionNameTable French=GetTable("fr");
            ChampionNameTable English=GetTable("en");

            Assert.Equal("16.24.1", French.Version);
            Assert.Equal(23, French.Names.Count);
            Assert.Equal(21, English.Names.Count);

            Assert.All(French.Names, Pair=>Assert.NotEqual(Pair.Key, Pair.Value));
            Assert.All(English.Names, Pair=>Assert.NotEqual(Pair.Key, Pair.Value));
            Assert.All(English.Names, Pair=>Assert.True(French.Names.ContainsKey(Pair.Key), Pair.Key));

        }// No line says "Ahri" is "Ahri"; every English exception is also a French one.

        [Fact]
        public void FilterListsDisplayNamesSortedAndKeepsTheInternalChoice()
        {

            StatsFilterViewModel Filter=new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc, Names);

            Filter.SetChampions(new List<string> { "Zoe", "Zyra", "MasterYi", "Ahri", "MonkeyKing", "Ahri" });

            Assert.Equal(new List<string> { "Tous les champions", "Ahri", "Maître Yi", "Wukong", "Zoé", "Zyra" }, Filter.ChampionChoices);

            Filter.SelectedChampionIndex=2;

            Assert.Equal(new HashSet<string> { "MasterYi" }, Filter.GetFilter().ChampionNames);

        }// "Zoé" sorts before "Zyra" (accents do not push it to the end); the filter still uses the internal name.

        [Fact]
        public void ChangingTheLanguageRenamesAndReordersTheChoicesWithoutLosingTheChoice()
        {

            StatsFilterViewModel Filter=new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc, Names);

            Filter.SetChampions(new List<string> { "MasterYi", "Maokai" });

            Assert.Equal(new List<string> { "Tous les champions", "Maître Yi", "Maokai" }, Filter.ChampionChoices);

            Filter.SelectedChampionIndex=1;
            Localizer.SetLanguage("en");

            Assert.Equal(new List<string> { "All champions", "Maokai", "Master Yi" }, Filter.ChampionChoices);
            Assert.Equal(2, Filter.SelectedChampionIndex);
            Assert.Equal(new HashSet<string> { "MasterYi" }, Filter.GetFilter().ChampionNames);

        }// "Maître Yi" comes before "Maokai" in French, "Master Yi" after it in English; the chosen champion is still Master Yi.

        [Fact]
        public void FilterSummaryNamesTheChampionAsShown()
        {

            StatsFilterViewModel Filter=new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc, Names);

            Filter.SetChampions(new List<string> { "MasterYi", "Ahri" });
            Filter.SelectedChampionIndex=2;
            Filter.ApplyCommand.Execute(null);

            Assert.Contains(Filter.GetSummaryLines(), Line=>Line.Contains("Maître Yi", StringComparison.Ordinal));

        }// The PDF header and the screens read the same summary, so they show the display name too.

        [Fact]
        public async Task ChartsUseDisplayNames()
        {

            FakeStatsSource Source=new FakeStatsSource();
            StatsFilterViewModel Filter=new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc, Names);
            DetailedStatsViewModel Screen=new DetailedStatsViewModel(Source, ()=>new Dictionary<string, string> { { "p1", "Anna#EUW" } }, Filter, new NavigationService(), Localizer, TimeZoneInfo.Utc, null, Names);

            Source.Lines.Add(GetLine("M1", 0, GamePosition.Middle, "MasterYi"));
            Source.Lines.Add(GetLine("M2", 1, GamePosition.Middle, "MasterYi"));
            Source.Lines.Add(GetLine("M3", 2, GamePosition.Middle, "Ahri"));

            await ((AsyncRelayCommand)Screen.LoadCommand).RunAsync();

            Screen.SelectedKindIndex=(int)DetailedChartKind.BarsByChampion;

            Assert.Equal("Maître Yi (2)", Screen.ChartItems[0].Label);
            Assert.Equal("Ahri (1)", Screen.ChartItems[1].Label);

            Screen.SelectedKindIndex=(int)DetailedChartKind.PieByChampion;

            Assert.Equal("Maître Yi", Screen.ChartItems[0].Label);

        }// Bars and pie slices show "Maître Yi", not "MasterYi".

        [Fact]
        public async Task DatabaseListAndDetailUseDisplayNames()
        {

            FakeStatsSource Source=new FakeStatsSource();
            StatsFilterViewModel Filter=new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc, Names);
            DatabaseViewModel Screen=new DatabaseViewModel(Source, ()=>new Dictionary<string, string> { { "p1", "Anna#EUW" } }, Filter, new NavigationService(), Localizer, TimeZoneInfo.Utc, Names);

            Source.Lines.Add(GetLine("M1", 0, GamePosition.Middle, "MasterYi"));
            Source.Opponents["M1"]=new List<StoredOpponent> { new StoredOpponent(0, GamePosition.Top, "MonkeyKing", null) };

            await ((AsyncRelayCommand)Screen.LoadCommand).RunAsync();

            Assert.Equal("Maître Yi", Screen.Games[0].ChampionsText);

            Screen.SelectedGame=Screen.Games[0];

            Assert.Equal("Maître Yi", Screen.Detail!.Team[0].ChampionText);
            Assert.Equal("Wukong", Screen.Detail.OpponentRows[0].ChampionText);

        }// The list, our team and the opponents of a game all show display names; the database keeps internal names.

    }

}
