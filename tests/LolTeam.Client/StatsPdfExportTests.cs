// Tests of the PDF export of the statistics screens: header texts, filters of the last applied state, file name, failures and a real screen.
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Pdf;
using LolTeam.Client.Tests.Support;
using LolTeam.Client.ViewModels;
using LolTeam.Client.Views;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Model;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Xunit;

namespace LolTeam.Client.Tests
{

    [Collection("Headless Avalonia")]
    public sealed class StatsPdfExportTests
    {

        private static readonly DateTimeOffset Start=new DateTimeOffset(2027, 3, 1, 18, 0, 0, TimeSpan.Zero);

        private readonly Localizer Localizer=new Localizer();
        private readonly NavigationService Navigation=new NavigationService();
        private readonly FakeStatsSource Source=new FakeStatsSource();
        private readonly Dictionary<string, string> Names=new Dictionary<string, string> { { "p1", "Anna#EUW" }, { "p2", "Bob#EUW" } };
        private readonly RecordingExporter Exporter=new RecordingExporter();
        private readonly StatsFilterViewModel Filter;
        private readonly GlobalStatsViewModel Screen;

        public StatsPdfExportTests()
        {

            Filter=new StatsFilterViewModel(Localizer, TimeZoneInfo.Utc);
            Filter.SetPlayers(new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("p1", "Anna#EUW"), new KeyValuePair<string, string>("p2", "Bob#EUW") });

            StatsPdfExport PdfExport=new StatsPdfExport(Exporter, Localizer, Filter, ()=>"Les Testeurs", new ManualTimeProvider(new DateTimeOffset(2027, 1, 2, 9, 30, 0, TimeSpan.Zero)), TimeZoneInfo.Utc);

            Screen=new GlobalStatsViewModel(Source, ()=>Names, Filter, Navigation, Localizer, PdfExport);

        }// A screen with an exporter that only records what it is given.

        [Fact]
        public void ReportHasTitleTeamDateAndFilters()
        {

            bool Done=Screen.SetPdfWritten(new byte[] { 1, 2, 3 }, new MemoryStream());

            Assert.True(Done);
            Assert.NotNull(Exporter.Last);
            Assert.Equal("Statistiques globales", Exporter.Last.Title);
            Assert.Equal("Les Testeurs", Exporter.Last.TeamName);
            Assert.Equal("2027-01-02 09:30", Exporter.Last.DateText);
            Assert.Equal(new byte[] { 1, 2, 3 }, Exporter.Last.ImagePng);
            Assert.StartsWith("Team of Legends ", Exporter.Last.FooterText, StringComparison.Ordinal);
            Assert.Single(Exporter.Last.FilterLines);
            Assert.Equal("Aucun filtre : toutes les parties sont comptées", Exporter.Last.FilterLines[0]);

        }// Without filter the header says so instead of leaving a blank.

        [Fact]
        public void FiltersPrintedAreTheLastAppliedOnesNotTheBoxesInEdition()
        {

            Filter.FromDate=new DateTime(2027, 3, 10);
            Filter.ToDate=new DateTime(2027, 3, 12);
            Filter.ApplyCommand.Execute(null);

            // Changed after "Apply": the numbers on screen still use the applied filter, so the PDF must print it too.
            Filter.FromDate=new DateTime(2020, 1, 1);
            Filter.Queues[0].IsSelected=false;

            IReadOnlyList<string> Lines=Filter.GetSummaryLines();

            Assert.Single(Lines);
            Assert.Equal("Période : du 2027-03-10 au 2027-03-12", Lines[0]);

        }// What is printed is what the numbers were computed with.

        [Fact]
        public void EveryRestrictionHasItsOwnLine()
        {

            Filter.FromDate=new DateTime(2027, 3, 10);
            Filter.Queues[0].IsSelected=false;
            Filter.Positions[1].IsSelected=false;
            Filter.Players[1].IsSelected=false;
            Filter.SelectedSubstituteIndex=1;
            Filter.IncludeRemakes=true;
            Filter.ApplyCommand.Execute(null);

            IReadOnlyList<string> Lines=Filter.GetSummaryLines();

            Assert.Equal(6, Lines.Count);
            Assert.Equal("Période : depuis le 2027-03-10", Lines[0]);
            Assert.StartsWith("Files : ", Lines[1], StringComparison.Ordinal);
            Assert.DoesNotContain(Filter.Queues[0].Label, Lines[1], StringComparison.Ordinal);
            Assert.Contains(Filter.Queues[1].Label, Lines[1], StringComparison.Ordinal);
            Assert.StartsWith("Postes : ", Lines[2], StringComparison.Ordinal);
            Assert.DoesNotContain(Filter.Positions[1].Label, Lines[2], StringComparison.Ordinal);
            Assert.Equal("Joueurs : Anna#EUW", Lines[3]);
            Assert.Equal("Remplaçants : Titulaires seulement", Lines[4]);
            Assert.Equal("Les remakes sont comptés", Lines[5]);

        }// Period, queues, positions, players, substitutes and remakes are each written.

        [Fact]
        public void SummaryFollowsTheLanguage()
        {

            Filter.ToDate=new DateTime(2027, 3, 12);
            Filter.ApplyCommand.Execute(null);
            Localizer.SetLanguage("en");

            Assert.Equal("Period: until 2027-03-12", Filter.GetSummaryLines()[0]);

            Localizer.SetLanguage("fr");

        }// The language can change after the filter was applied.

        [Fact]
        public void FileNameHasTitleAndDateAndOnlySafeCharacters()
        {

            Assert.Equal("Team of Legends - Statistiques globales - 2027-01-02.pdf", Screen.GetPdfFileName());

        }// Accents are letters and stay; the name is safe on every system.

        [Fact]
        public void ExportFailureBecomesAMessage()
        {

            Exporter.Failure=new InvalidOperationException("disk full");

            bool Done=Screen.SetPdfWritten(new byte[] { 1 }, new MemoryStream());

            Assert.False(Done);
            Assert.Equal("L'export PDF a échoué : disk full", Screen.ExportStatus);

        }// A failing writer does not close the application.

        [Fact]
        public void SavedFileNameIsShown()
        {

            Screen.SetExportSaved("a.pdf");

            Assert.Equal("PDF enregistré : a.pdf", Screen.ExportStatus);

        }// Message after a successful export.

        [Fact]
        public void ButtonIsHiddenWhenThereIsNoPdfWriter()
        {

            GlobalStatsViewModel Bare=new GlobalStatsViewModel(Source, ()=>Names, Filter, Navigation, Localizer);

            Assert.False(Bare.IsExportAvailable);
            Assert.True(Screen.IsExportAvailable);
            Assert.False(Bare.SetPdfWritten(new byte[] { 1 }, new MemoryStream()));

        }// No writer, no button.

        [Fact]
        public void RealScreenIsCapturedAndWrittenAsPdf()
        {

            Source.Lines.Add(GetLine("M1", "p1", 0, true, 8, 2, 10));
            Source.Lines.Add(GetLine("M2", "p1", 1, false, 2, 4, 6));
            Source.Lines.Add(GetLine("M3", "p2", 2, true, 4, 0, 6));

            byte[] Pdf=WindowLoadingTests.GetOnUiThread(()=>
            {

                StatsPdfExport PdfExport=new StatsPdfExport(new PdfSharpExporter(), Localizer, Filter, ()=>"Les Testeurs", TimeProvider.System, TimeZoneInfo.Utc);
                GlobalStatsViewModel Real=new GlobalStatsViewModel(Source, ()=>Names, Filter, Navigation, Localizer, PdfExport);
                GlobalStatsView View=new GlobalStatsView { DataContext=Real };
                Window Host=new Window { Width=1100, Height=700, Content=View };

                Host.Show();
                ((AsyncRelayCommand)Real.LoadCommand).RunAsync().GetAwaiter().GetResult();
                Dispatcher.UIThread.RunJobs();
                Host.UpdateLayout();

                Control Results=View.FindControl<Control>("Results")!;
                byte[] Png=ControlPngCapture.GetPng(Results);

                using MemoryStream Output=new MemoryStream();

                Assert.True(Real.SetPdfWritten(Png, Output));
                Host.Close();

                return Output.ToArray();

            });

            using PdfDocument Document=PdfReader.Open(new MemoryStream(Pdf), PdfDocumentOpenMode.Import);

            Assert.True(Document.PageCount>=1);

            // A picture with transparency is written with a soft mask, and the half-transparent edges of the text come out too dark in readers: the capture must be opaque.
            Assert.DoesNotContain("/SMask", System.Text.Encoding.Latin1.GetString(Pdf), StringComparison.Ordinal);

        }// The named results panel of the real view is captured and ends up in a readable PDF, without transparency.

        private static PlayerGameLine GetLine(string MatchId, string Puuid, int Day, bool Win, int Kills, int Deaths, int Assists)
        {

            return new PlayerGameLine
            {

                MatchId=MatchId,
                Puuid=Puuid,
                GameStart=Start.AddDays(Day),
                QueueKind=QueueKind.Flex,
                Position=GamePosition.Middle,
                ChampionName="Ahri",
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

        private sealed class RecordingExporter : IPdfExporter
        {

            public PdfReport? Last { get; private set; }

            public Exception? Failure { get; set; }

            public void SetReportWritten(PdfReport Report, Stream Output)
            {

                if(Failure is not null)
                    throw Failure;

                Last=Report;

            }// Keeps the report instead of writing a file.

        }

    }

}
