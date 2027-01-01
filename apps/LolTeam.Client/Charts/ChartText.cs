// Draws a line of text on a chart, left, centered or right of a point.
using System;
using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace LolTeam.Client.Charts
{

    internal static class ChartText
    {

        public const double FontSize=12;

        public static FormattedText GetFormatted(string Text, IBrush Brush)
        {

            return new FormattedText(Text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Typeface.Default, FontSize, Brush);

        }// The text ready to be drawn (also used to measure it).

        public static void SetDrawn(DrawingContext Context, string Text, double X, double Y, ChartAlignment Alignment)
        {

            FormattedText Formatted=GetFormatted(Text, ChartPalette.TextBrush);
            double Left=X;

            if(Alignment==ChartAlignment.Center)
                Left=X-Formatted.Width/2;

            if(Alignment==ChartAlignment.Right)
                Left=X-Formatted.Width;

            Context.DrawText(Formatted, new Point(Left, Y-Formatted.Height/2));

        }// Draws the text with its vertical middle at Y.

    }

}
