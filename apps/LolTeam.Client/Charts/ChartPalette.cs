// Colors of the charts: a series color, a text color and a set of colors for slices. Values follow the theme palette of the application.
using System;
using Avalonia.Media;

namespace LolTeam.Client.Charts
{

    public static class ChartPalette
    {

        private static readonly IBrush[] SliceBrushes=
        {

            new SolidColorBrush(Color.Parse("#15325C")),
            new SolidColorBrush(Color.Parse("#C8A951")),
            new SolidColorBrush(Color.Parse("#3FC1D9")),
            new SolidColorBrush(Color.Parse("#8A94A6")),
            new SolidColorBrush(Color.Parse("#B5523B")),
            new SolidColorBrush(Color.Parse("#5B8C5A")),

        };

        // Color of the "others" slice: neutral, so that it is never mistaken for a real entry.
        public static readonly IBrush OthersBrush=new SolidColorBrush(Color.Parse("#C4CAD4"));

        public static readonly IBrush SeriesBrush=new SolidColorBrush(Color.Parse("#15325C"));
        public static readonly IBrush TextBrush=new SolidColorBrush(Color.Parse("#2B3443"));
        public static readonly IBrush GridBrush=new SolidColorBrush(Color.Parse("#E6E9EE"));

        public static int SliceColorCount
        {

            get
            {

                return SliceBrushes.Length;

            }

        }// Number of different slice colors.

        public static IBrush GetSliceBrush(int Index)
        {

            return SliceBrushes[Index%SliceBrushes.Length];

        }// Color of the slice at this position (the colors start again after the last one).

    }

}
