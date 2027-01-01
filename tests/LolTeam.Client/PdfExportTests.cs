// Checks the PDF export: pages, header text, picture slicing and the embedded font, with a picture taken from a real control.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using LolTeam.Client.Services.Pdf;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using Xunit;

namespace LolTeam.Client.Tests
{

    [Collection("Headless Avalonia")]
    public sealed class PdfExportTests
    {

        [Fact]
        public void ShortReportFitsOnOnePage()
        {

            byte[] Png=GetPngOfControl(400, 200);

            using PdfDocument Document=GetExported(GetReport(Png));

            Assert.Equal(1, Document.PageCount);
            Assert.True(Document.Pages[0].Width.Point>Document.Pages[0].Height.Point, "The page must be in landscape.");

        }// A small picture needs one page.

        [Fact]
        public void TallReportIsSlicedOverSeveralPages()
        {

            byte[] Png=GetPngOfControl(400, 2400);

            using PdfDocument Document=GetExported(GetReport(Png));

            Assert.True(Document.PageCount>=3, "A picture six times taller than wide must need several landscape pages, got "+Document.PageCount);

        }// A tall picture is cut over pages instead of being shrunk.

        [Fact]
        public void PictureIsEmbeddedOnlyOnceEvenOnManyPages()
        {

            byte[] Png=GetPngOfControl(400, 2400);

            byte[] Pdf=GetExportedBytes(GetReport(Png));
            string Text=Encoding.Latin1.GetString(Pdf);

            Assert.Equal(1, CountOccurrences(Text, "/Subtype/Image")+CountOccurrences(Text, "/Subtype /Image"));

        }// The same image object is written once in the file.

        [Fact]
        public void HeaderTextIsKeptAsRealText()
        {

            byte[] Png=GetPngOfControl(400, 200);
            byte[] Pdf=GetExportedBytes(GetReport(Png));
            string Text=Encoding.Latin1.GetString(Pdf);

            Assert.StartsWith("%PDF", Text);
            Assert.Contains("Liberation#20Sans", Text);
            Assert.DoesNotContain("Arial", Text);
            Assert.Contains("Global statistics", Text);// Title of the document properties (not compressed).

        }// The fonts are embedded and the document is named; the header is not a picture.

        [Fact]
        public void ExportCanBeRepeatedInTheSameProcess()
        {

            byte[] Png=GetPngOfControl(400, 200);

            GetExportedBytes(GetReport(Png));

            byte[] Second=GetExportedBytes(GetReport(Png));

            Assert.True(Second.Length>1000);

        }// The font resolver is installed once; a second export must not fail.

        private static PdfReport GetReport(byte[] Png)
        {

            return new PdfReport
            {

                Title="Global statistics",
                TeamName="Les Testeurs",
                DateText="2027-01-02",
                FilterLines=new List<string> { "Period: 2026-12-01 to 2026-12-31", "Queues: Flex, Clash, Tournament, a very long list of values that must be cut over several lines because the page is not wide enough to hold all of it at once in a single row of text" },
                ImagePng=Png,
                FooterText="Team of Legends 0.1.0",

            };

        }// A report with two filter lines, one of them long enough to be wrapped.

        private static byte[] GetPngOfControl(int Width, int Height)
        {

            return WindowLoadingTests.GetOnUiThread(()=>
            {

                Border Target=new Border { Width=Width, Height=Height, Background=Brushes.SteelBlue, Child=new TextBlock { Text="Sample", Foreground=Brushes.White } };

                Target.Measure(new Size(Width, Height));
                Target.Arrange(new Rect(0, 0, Width, Height));
                Dispatcher.UIThread.RunJobs();

                return ControlPngCapture.GetPng(Target);

            });

        }// A coloured rectangle of the asked size, captured as PNG.

        private static byte[] GetExportedBytes(PdfReport Report)
        {

            using MemoryStream Output=new MemoryStream();

            new PdfSharpExporter().SetReportWritten(Report, Output);

            return Output.ToArray();

        }// The PDF bytes of a report.

        private static PdfDocument GetExported(PdfReport Report)
        {

            return PdfReader.Open(new MemoryStream(GetExportedBytes(Report)), PdfDocumentOpenMode.Import);

        }// The PDF read back to count its pages.

        private static int CountOccurrences(string Text, string Part)
        {

            int Count=0;

            for(int Position=Text.IndexOf(Part, StringComparison.Ordinal); Position>=0; Position=Text.IndexOf(Part, Position+Part.Length, StringComparison.Ordinal))
                Count++;

            return Count;

        }// How many times the text appears.

    }

}
