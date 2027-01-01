// Tests of the real statistics source (SQLite) and of the text formatter.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using LolTeam.Client.LocalData;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Stats;
using LolTeam.Client.Tests.Support;
using LolTeam.Stats.Catalog;
using LolTeam.Stats.Model;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class StatsSourceTests : IDisposable
    {

        private static readonly DateTimeOffset Start=new DateTimeOffset(2027, 3, 1, 18, 0, 0, TimeSpan.Zero);

        private readonly TemporaryFolder Folder=new TemporaryFolder();
        private readonly CancellationToken CancelToken=TestContext.Current.CancellationToken;

        public void Dispose()
        {

            Folder.Dispose();

        }// Deletes the temporary folder.

        [Fact]
        public async Task NoDatabaseFileMeansNoLinesAndNoFileIsCreated()
        {

            string Path=Folder.GetFile("absent.db");
            FakeSettingsStore Settings=new FakeSettingsStore { Current=new AppSettings { DatabasePath=Path } };

            IReadOnlyList<PlayerGameLine> Lines=await new SqliteStatsSource(Settings).GetLinesAsync(null, null, CancelToken);

            Assert.Empty(Lines);
            Assert.False(File.Exists(Path));

        }// Looking does not create an empty database.

        [Fact]
        public async Task EmptyPathMeansNoLines()
        {

            FakeSettingsStore Settings=new FakeSettingsStore { Current=new AppSettings { DatabasePath=" " } };

            Assert.Empty(await new SqliteStatsSource(Settings).GetLinesAsync(null, null, CancelToken));

        }// Not configured yet.

        [Fact]
        public async Task LinesAreReadBetweenTheTwoDatesBothIncluded()
        {

            string Path=Folder.GetFile("data.db");
            SqliteDatabase Database=new SqliteDatabase(Path);

            Database.SetMigrated();

            SqliteMatchRepository Repository=new SqliteMatchRepository(Database);

            for(int Day=0; Day<3; Day++)
            {

                DateTimeOffset GameStart=Start.AddDays(Day);

                await Repository.SetMatchStoredAsync(new StoredMatch("M"+Day, "EUW1", GameStart, 440, 1800, 2, "{}"), new List<PlayerGameLine> { new PlayerGameLine { MatchId="M"+Day, Puuid="p1", GameStart=GameStart, ChampionName="Ahri", LinesVersion=2 } }, CancelToken);

            }

            FakeSettingsStore Settings=new FakeSettingsStore { Current=new AppSettings { DatabasePath=Path } };
            IReadOnlyList<PlayerGameLine> Lines=await new SqliteStatsSource(Settings).GetLinesAsync(Start, Start.AddDays(1), CancelToken);

            Assert.Equal(2, Lines.Count);
            Assert.Equal("Ahri", Lines[0].ChampionName);

        }// The game exactly at each limit is included.

        [Theory]
        [InlineData(1234.0, StatFormat.Count, "fr", "1 234")]
        [InlineData(1234.0, StatFormat.Count, "en", "1,234")]
        [InlineData(2.345, StatFormat.Fractional, "fr", "2,35")]
        [InlineData(2.345, StatFormat.Fractional, "en", "2.35")]
        [InlineData(0.5423, StatFormat.Percentage, "fr", "54,2 %")]
        [InlineData(0.5423, StatFormat.Percentage, "en", "54.2 %")]
        [InlineData(0.0, StatFormat.Percentage, "en", "0.0 %")]
        public void ValuesAreWrittenInTheNumberStyleOfTheLanguage(double Value, StatFormat Format, string Language, string Expected)
        {

            string Text=StatTextFormatter.GetText(Value, Format, Language);

            // French groups thousands with a non-breaking space: compared as a normal space.
            Assert.Equal(Expected, Text.Replace('\u202f', ' ').Replace('\u00a0', ' '));

        }// French: comma and space; English: point and comma.

    }

}
