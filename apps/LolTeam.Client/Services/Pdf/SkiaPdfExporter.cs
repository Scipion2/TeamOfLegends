// Writes a statistics report as a PDF with SkiaSharp (MIT, already used by Avalonia): header as real text, results as a picture sliced over landscape A4 pages.
using System;
using System.Collections.Generic;
using System.IO;
using SkiaSharp;

namespace LolTeam.Client.Services.Pdf
{

    public sealed class SkiaPdfExporter : IPdfExporter
    {

        private const float PageWidth=842;// A4 landscape in points (1/72 inch).
        private const float PageHeight=595;
        private const float PageMargin=36;// Points around the content.
        private const float FooterHeight=18;
        private const float LineGap=3;
        private const float TitleSize=18;
        private const float TextSize=10;
        private const float SmallSize=9;

        public void SetReportWritten(PdfReport Report, Stream Output)
        {

            using SKImage? Image=SKImage.FromEncodedData(Report.ImagePng);

            if(Image is null)
                throw new InvalidOperationException("The picture of the results could not be read.");

            SKDocumentPdfMetadata Metadata=new SKDocumentPdfMetadata { Title=Report.Title, Creator="Team of Legends", Producer="Team of Legends" };

            using SKFont TitleFont=new SKFont(EmbeddedFonts.GetBold(), TitleSize);
            using SKFont TextFont=new SKFont(EmbeddedFonts.GetRegular(), TextSize);
            using SKFont SmallFont=new SKFont(EmbeddedFonts.GetRegular(), SmallSize);
            using SKPaint Black=new SKPaint { Color=SKColors.Black, IsAntialias=true };
            using SKPaint Grey=new SKPaint { Color=new SKColor(105, 105, 105), IsAntialias=true };

            float ContentWidth=PageWidth-2*PageMargin;
            float ContentBottom=PageHeight-PageMargin-FooterHeight;
            float Scale=ContentWidth/Image.Width;
            float ScaledHeight=Image.Height*Scale;

            List<string> FilterLines=GetWrappedLines(SmallFont, Report.FilterLines, ContentWidth);
            float HeaderBottom=GetHeaderBottom(FilterLines.Count);
            int PageCount=GetPageCount(HeaderBottom, ContentBottom, ScaledHeight);
            float Offset=0;

            using SKDocument Document=SKDocument.CreatePdf(Output, Metadata);

            for(int PageIndex=0; PageIndex<PageCount; PageIndex++)
            {

                SKCanvas Canvas=Document.BeginPage(PageWidth, PageHeight);
                float Top=PageIndex==0 ? HeaderBottom : PageMargin;
                float AreaHeight=ContentBottom-Top;

                if(PageIndex==0)
                    SetHeaderWritten(Canvas, Report, FilterLines, TitleFont, TextFont, SmallFont, Black, Grey);

                // The whole picture is drawn, moved up by what the previous pages already showed; the clip keeps only this page's slice.
                Canvas.Save();
                Canvas.ClipRect(new SKRect(PageMargin, Top, PageMargin+ContentWidth, Top+AreaHeight));
                Canvas.DrawImage(Image, new SKRect(PageMargin, Top-Offset, PageMargin+ContentWidth, Top-Offset+ScaledHeight), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
                Canvas.Restore();

                SetFooterWritten(Canvas, Report.FooterText, PageIndex+1, PageCount, SmallFont, Grey);

                Document.EndPage();

                Offset+=AreaHeight;

            }

            Document.Close();

        }// One header on the first page, the picture cut in slices, a footer with the page number on every page.

        private static int GetPageCount(float HeaderBottom, float ContentBottom, float ScaledHeight)
        {

            float FirstArea=ContentBottom-HeaderBottom;
            float NextArea=ContentBottom-PageMargin;

            if(ScaledHeight<=FirstArea)
                return 1;

            return 1+(int)Math.Ceiling((ScaledHeight-FirstArea)/NextArea);

        }// Pages needed: the first one (under the header) then full pages.

        private static float GetHeaderBottom(int FilterLineCount)
        {

            float Y=PageMargin+TitleSize+LineGap*2;

            Y+=TextSize+LineGap*2;
            Y+=FilterLineCount*(SmallSize+LineGap);

            return Y+LineGap*3;

        }// Height where the results start: title, team and date line, then one line per filter.

        private static void SetHeaderWritten(SKCanvas Canvas, PdfReport Report, List<string> FilterLines, SKFont TitleFont, SKFont TextFont, SKFont SmallFont, SKPaint Black, SKPaint Grey)
        {

            float Y=PageMargin;

            Canvas.DrawText(Report.Title, PageMargin, Y+TitleSize, SKTextAlign.Left, TitleFont, Black);
            Y+=TitleSize+LineGap*2;

            string Identity=Report.TeamName.Length==0 ? Report.DateText : Report.TeamName+" - "+Report.DateText;

            Canvas.DrawText(Identity, PageMargin, Y+TextSize, SKTextAlign.Left, TextFont, Black);
            Y+=TextSize+LineGap*2;

            for(int Index=0; Index<FilterLines.Count; Index++)
            {

                Canvas.DrawText(FilterLines[Index], PageMargin, Y+SmallSize, SKTextAlign.Left, SmallFont, Grey);
                Y+=SmallSize+LineGap;

            }

        }// Title, team and date, then one line per active filter.

        private static void SetFooterWritten(SKCanvas Canvas, string FooterText, int PageNumber, int PageCount, SKFont SmallFont, SKPaint Grey)
        {

            float Y=PageHeight-PageMargin;

            Canvas.DrawText(FooterText, PageMargin, Y, SKTextAlign.Left, SmallFont, Grey);
            Canvas.DrawText(PageNumber+" / "+PageCount, PageWidth-PageMargin, Y, SKTextAlign.Right, SmallFont, Grey);

        }// Application name on the left, page number on the right.

        private static List<string> GetWrappedLines(SKFont Font, IReadOnlyList<string> Lines, float Width)
        {

            List<string> Wrapped=new List<string>();

            for(int LineIndex=0; LineIndex<Lines.Count; LineIndex++)
            {

                string[] Words=Lines[LineIndex].Split(' ');
                string Current=string.Empty;

                for(int WordIndex=0; WordIndex<Words.Length; WordIndex++)
                {

                    string Candidate=Current.Length==0 ? Words[WordIndex] : Current+" "+Words[WordIndex];

                    if(Current.Length>0 && Font.MeasureText(Candidate)>Width)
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
