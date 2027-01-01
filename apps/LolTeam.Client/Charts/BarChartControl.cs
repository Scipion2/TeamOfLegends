// Horizontal bar chart drawn by hand: one row per entry with its label on the left, the bar, and the value at the end of the bar.
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LolTeam.Client.Charts
{

    public sealed class BarChartControl : Control
    {

        public static readonly StyledProperty<IReadOnlyList<ChartItem>?> ItemsProperty=AvaloniaProperty.Register<BarChartControl, IReadOnlyList<ChartItem>?>(nameof(Items));

        private const double RowHeight=30;
        private const double BarHeight=18;
        private const double LabelWidth=180;
        private const double ValueWidth=80;
        private const double DefaultWidth=640;

        static BarChartControl()
        {

            AffectsRender<BarChartControl>(ItemsProperty);
            AffectsMeasure<BarChartControl>(ItemsProperty);

        }// A new list redraws and measures the chart again.

        public IReadOnlyList<ChartItem>? Items
        {

            get
            {

                return GetValue(ItemsProperty);

            }

            set
            {

                SetValue(ItemsProperty, value);

            }

        }// The entries to draw.

        protected override Size MeasureOverride(Size AvailableSize)
        {

            int Count=Items is null ? 0 : Items.Count;
            double Width=double.IsInfinity(AvailableSize.Width) ? DefaultWidth : AvailableSize.Width;

            return new Size(Width, Count*RowHeight);

        }// One row per entry; the width is the available one.

        public override void Render(DrawingContext Context)
        {

            IReadOnlyList<ChartItem>? Entries=Items;

            if(Entries is null || Entries.Count==0)
                return;

            double Maximum=0;

            for(int Index=0; Index<Entries.Count; Index++)
                Maximum=Math.Max(Maximum, Entries[Index].Value);

            double BarSpace=Math.Max(10, Bounds.Width-LabelWidth-ValueWidth);

            for(int Index=0; Index<Entries.Count; Index++)
            {

                double Middle=Index*RowHeight+RowHeight/2;
                double Length=Maximum<=0 ? 0 : BarSpace*Math.Max(0, Entries[Index].Value)/Maximum;

                ChartText.SetDrawn(Context, Entries[Index].Label, LabelWidth-8, Middle, ChartAlignment.Right);
                Context.DrawRectangle(ChartPalette.SeriesBrush, null, new Rect(LabelWidth, Middle-BarHeight/2, Math.Max(1, Length), BarHeight));
                ChartText.SetDrawn(Context, Entries[Index].ValueText, LabelWidth+Math.Max(1, Length)+6, Middle, ChartAlignment.Left);

            }

        }// Draws every row; the longest bar fills the space and the others are in proportion (a value of 0 shows a one-pixel bar).

    }

}
