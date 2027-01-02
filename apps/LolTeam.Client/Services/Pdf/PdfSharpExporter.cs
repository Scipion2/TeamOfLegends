// Writes a statistics report as a PDF with PDFsharp (pinned to 6.2.4, the last MIT release): header as real text, results as a picture sliced over landscape A4 pages.
using System;
using System.Collections.Generic;
using System.IO;
using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace LolTeam.Client.Services.Pdf
{

    public sealed class PdfSharpExporter : IPdfExporter
    {

        private const double PageMargin=36;// Points (1/72 inch) around the content.
        private const double FooterHeight=18;
        private const double LineGap=3;
        private const double TitleSize=18;
        private const double TextSize=10;
        private const double SmallSize=9;

        public void SetReportWritten(PdfReport Report, Stream Output)
        {

            EmbeddedFontResolver.SetInstalled();

            using PdfDocument Document=new PdfDocument();
            using MemoryStream ImageBytes=new MemoryStream(Report.ImagePng);
            using XImage Image=XImage.FromStream(ImageBytes);

            Document.Info.Title=Report.Title;
            Document.Info.Creator="Team of Legends";

            XFont TitleFont=new XFont(EmbeddedFontResolver.EmbeddedFamilyName, TitleSize, XFontStyleEx.Bold);
            XFont TextFont=new XFont(EmbeddedFontResolver.EmbeddedFamilyName, TextSize, XFontStyleEx.Regular);
            XFont SmallFont=new XFont(EmbeddedFontResolver.EmbeddedFamilyName, SmallSize, XFontStyleEx.Regular);

            PdfPage FirstPage=GetPageAdded(Document);
            double ContentWidth=FirstPage.Width.Point-2*PageMargin;
            double ContentBottom=FirstPage.Height.Point-PageMargin-FooterHeight;
            double Scale=ContentWidth/Image.PixelWidth;
            double ScaledHeight=Image.PixelHeight*Scale;

            using XGraphics FirstGraphics=XGraphics.FromPdfPage(FirstPage);

            List<string> FilterLines=GetWrappedLines(FirstGraphics, SmallFont, Report.FilterLines, ContentWidth);
            double HeaderBottom=SetHeaderWritten(FirstGraphics, Report, FilterLines, TitleFont, TextFont, SmallFont);
            int PageCount=GetPageCount(HeaderBottom, ContentBottom, ScaledHeight);
            double Offset=0;

            for(int PageIndex=0; PageIndex<PageCount; PageIndex++)
            {

                PdfPage Page=PageIndex==0 ? FirstPage : GetPageAdded(Document);
                XGraphics Graphics=PageIndex==0 ? FirstGraphics : XGraphics.FromPdfPage(Page);
                double Top=PageIndex==0 ? HeaderBottom : PageMargin;
                double AreaHeight=ContentBottom-Top;

                // The whole picture is drawn, moved up by what the previous pages already showed; the clip keeps only this page's slice.
                Graphics.Save();
                Graphics.IntersectClip(new XRect(PageMargin, Top, ContentWidth, AreaHeight));
                Graphics.DrawImage(Image, PageMargin, Top-Offset, ContentWidth, ScaledHeight);
                Graphics.Restore();

                SetFooterWritten(Graphics, Page, Report.FooterText, PageIndex+1, PageCount, SmallFont);

                Offset+=AreaHeight;

                if(PageIndex>0)
                    Graphics.Dispose();

            }

            Document.Save(Output, false);

        }// One header on the first page, the picture cut in slices, a footer with the page number on every page.

        private static PdfPage GetPageAdded(PdfDocument Document)
        {

            PdfPage Page=Document.AddPage();

            Page.Size=PageSize.A4;
            Page.Orientation=PageOrientation.Landscape;

            return Page;

        }// A new landscape A4 page.

        private static int GetPageCount(double HeaderBottom, double ContentBottom, double ScaledHeight)
        {

            double FirstArea=ContentBottom-HeaderBottom;
            double NextArea=ContentBottom-PageMargin;

            if(ScaledHeight<=FirstArea)
                return 1;

            return 1+(int)Math.Ceiling((ScaledHeight-FirstArea)/NextArea);

        }// Pages needed: the first one (under the header) then full pages.

        private static double SetHeaderWritten(XGraphics Graphics, PdfReport Report, List<string> FilterLines, XFont TitleFont, XFont TextFont, XFont SmallFont)
        {

            double Y=PageMargin;

            Graphics.DrawString(Report.Title, TitleFont, XBrushes.Black, new XPoint(PageMargin, Y+TitleSize), XStringFormats.BottomLeft);
            Y+=TitleSize+LineGap*2;

            string Identity=Report.TeamName.Length==0 ? Report.DateText : Report.TeamName+" - "+Report.DateText;

            Graphics.DrawString(Identity, TextFont, XBrushes.Black, new XPoint(PageMargin, Y+TextSize), XStringFormats.BottomLeft);
            Y+=TextSize+LineGap*2;

            for(int Index=0; Index<FilterLines.Count; Index++)
            {

                Graphics.DrawString(FilterLines[Index], SmallFont, XBrushes.DimGray, new XPoint(PageMargin, Y+SmallSize), XStringFormats.BottomLeft);
                Y+=SmallSize+LineGap;

            }

            return Y+LineGap*3;

        }// Title, team and date, then one line per active filter; returns the height where the results start.

        private static void SetFooterWritten(XGraphics Graphics, PdfPage Page, string FooterText, int PageNumber, int PageCount, XFont SmallFont)
        {

            double Y=Page.Height.Point-PageMargin;

            Graphics.DrawString(FooterText, SmallFont, XBrushes.DimGray, new XPoint(PageMargin, Y), XStringFormats.BottomLeft);
            Graphics.DrawString(PageNumber+" / "+PageCount, SmallFont, XBrushes.DimGray, new XPoint(Page.Width.Point-PageMargin, Y), XStringFormats.BottomRight);

        }// Application name on the left, page number on the right.

        private static List<string> GetWrappedLines(XGraphics Graphics, XFont Font, IReadOnlyList<string> Lines, double Width)
        {

            List<string> Wrapped=new List<string>();

            for(int LineIndex=0; LineIndex<Lines.Count; LineIndex++)
            {

                string[] Words=Lines[LineIndex].Split(' ');
                string Current=string.Empty;

                for(int WordIndex=0; WordIndex<Words.Length; WordIndex++)
                {

                    string Candidate=Current.Length==0 ? Words[WordIndex] : Current+" "+Words[WordIndex];

                    if(Current.Length>0 && Graphics.MeasureString(Candidate, Font).Width>Width)
                    {

                        Wrapped.Add(Current);
                        Current=Words[WordIndex];

                    }
                    else
                        Current=Candidate;

                }

                Wrapped.Add(Current);

            }

            return Wrapped;

        }// Cuts each filter line on spaces so that no line goes out of the page.

    }

}
