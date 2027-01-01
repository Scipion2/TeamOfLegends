// Pie chart drawn by hand: one slice per entry, the first one starting at the top and going clockwise, with a legend on the right.
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LolTeam.Client.Charts
{

    public sealed class PieChartControl : Control
    {

        public static readonly StyledProperty<IReadOnlyList<ChartItem>?> ItemsProperty=AvaloniaProperty.Register<PieChartControl, IReadOnlyList<ChartItem>?>(nameof(Items));

        // Index of the entry drawn in the neutral "others" color; -1 when there is none.
        public static readonly StyledProperty<int> OthersIndexProperty=AvaloniaProperty.Register<PieChartControl, int>(nameof(OthersIndex), -1);

        private const double Diameter=240;
        private const double EdgeSpace=12;
        private const double LegendRowHeight=24;
        private const double DefaultWidth=640;

        static PieChartControl()
        {

            AffectsRender<PieChartControl>(ItemsProperty, OthersIndexProperty);
            AffectsMeasure<PieChartControl>(ItemsProperty);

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

        }// The slices to draw.

        public int OthersIndex
        {

            get
            {

                return GetValue(OthersIndexProperty);

            }

            set
            {

                SetValue(OthersIndexProperty, value);

            }

        }// Index of the "others" entry, or -1.

        protected override Size MeasureOverride(Size AvailableSize)
        {

            int Count=Items is null ? 0 : Items.Count;
            double Width=double.IsInfinity(AvailableSize.Width) ? DefaultWidth : AvailableSize.Width;

            return new Size(Width, Math.Max(Diameter+2*EdgeSpace, Count*LegendRowHeight+2*EdgeSpace));

        }// Tall enough for the pie and for the legend.

        public override void Render(DrawingContext Context)
        {

            IReadOnlyList<ChartItem>? Entries=Items;

            if(Entries is null || Entries.Count==0)
                return;

            double Total=0;

            for(int Index=0; Index<Entries.Count; Index++)
                Total+=Math.Max(0, Entries[Index].Value);

            if(Total<=0)
                return;

            Point Center=new Point(EdgeSpace+Diameter/2, EdgeSpace+Diameter/2);
            double Radius=Diameter/2;
            double StartAngle=-Math.PI/2;

            for(int Index=0; Index<Entries.Count; Index++)
            {

                double Share=Math.Max(0, Entries[Index].Value)/Total;
                IBrush Brush=Index==OthersIndex ? ChartPalette.OthersBrush : ChartPalette.GetSliceBrush(Index);

                if(Share>=1)
                    Context.DrawEllipse(Brush, null, Center, Radius, Radius);
                else if(Share>0)
                    Context.DrawGeometry(Brush, new Pen(Brushes.White, 1), GetSlice(Center, Radius, StartAngle, Share*2*Math.PI));

                StartAngle+=Share*2*Math.PI;

                double LegendY=EdgeSpace+Index*LegendRowHeight+LegendRowHeight/2;
                double LegendX=EdgeSpace*2+Diameter;

                Context.DrawRectangle(Brush, null, new Rect(LegendX, LegendY-6, 12, 12));
                ChartText.SetDrawn(Context, Entries[Index].Label+"  ("+Entries[Index].ValueText+")", LegendX+20, LegendY, ChartAlignment.Left);

            }

        }// Draws the slices in order, then one legend line per entry.

        private static StreamGeometry GetSlice(Point Center, double Radius, double StartAngle, double Sweep)
        {

            Point Start=new Point(Center.X+Radius*Math.Cos(StartAngle), Center.Y+Radius*Math.Sin(StartAngle));
            Point End=new Point(Center.X+Radius*Math.Cos(StartAngle+Sweep), Center.Y+Radius*Math.Sin(StartAngle+Sweep));
            StreamGeometry Geometry=new StreamGeometry();

            using(StreamGeometryContext Figure=Geometry.Open())
            {

                Figure.BeginFigure(Center, true);
                Figure.LineTo(Start);
                Figure.ArcTo(End, new Size(Radius, Radius), 0, Sweep>Math.PI, SweepDirection.Clockwise);
                Figure.EndFigure(true);

            }

            return Geometry;

        }// Shape of one slice: from the center to the start of the arc, along the arc, and back to the center.

    }

}
