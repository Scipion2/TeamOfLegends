// Line chart drawn by hand: one point per entry, equally spaced, joined by a line. The vertical axis starts at 0.
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LolTeam.Client.Charts
{

    public sealed class LineChartControl : Control
    {

        public static readonly StyledProperty<IReadOnlyList<ChartItem>?> ItemsProperty=AvaloniaProperty.Register<LineChartControl, IReadOnlyList<ChartItem>?>(nameof(Items));

        private const double ChartHeight=280;
        private const double DefaultWidth=640;
        private const double LeftMargin=16;
        private const double RightMargin=24;
        private const double TopMargin=24;
        private const double BottomMargin=36;
        private const double PointRadius=4;
        private const int MaxValueLabels=12;
        private const int MaxAxisLabels=8;

        static LineChartControl()
        {

            AffectsRender<LineChartControl>(ItemsProperty);

        }// A new list redraws the chart.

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

        }// The points to draw, oldest first.

        protected override Size MeasureOverride(Size AvailableSize)
        {

            double Width=double.IsInfinity(AvailableSize.Width) ? DefaultWidth : AvailableSize.Width;

            return new Size(Width, ChartHeight);

        }// Fixed height; the width is the available one.

        public override void Render(DrawingContext Context)
        {

            IReadOnlyList<ChartItem>? Entries=Items;

            if(Entries is null || Entries.Count==0)
                return;

            double Maximum=0;

            for(int Index=0; Index<Entries.Count; Index++)
                Maximum=Math.Max(Maximum, Entries[Index].Value);

            if(Maximum<=0)
                Maximum=1;

            double Left=LeftMargin;
            double Right=Math.Max(Left+10, Bounds.Width-RightMargin);
            double Top=TopMargin;
            double Bottom=Bounds.Height-BottomMargin;
            Pen GridPen=new Pen(ChartPalette.GridBrush, 1);
            Pen LinePen=new Pen(ChartPalette.SeriesBrush, 2);

            Context.DrawLine(GridPen, new Point(Left, Bottom), new Point(Right, Bottom));
            Context.DrawLine(GridPen, new Point(Left, Top), new Point(Right, Top));

            List<Point> Points=new List<Point>();

            for(int Index=0; Index<Entries.Count; Index++)
            {

                // A single point is drawn in the middle.
                double X=Entries.Count==1 ? (Left+Right)/2 : Left+(Right-Left)*Index/(Entries.Count-1);
                double Y=Bottom-(Bottom-Top)*Math.Max(0, Entries[Index].Value)/Maximum;

                Points.Add(new Point(X, Y));

            }

            for(int Index=1; Index<Points.Count; Index++)
                Context.DrawLine(LinePen, Points[Index-1], Points[Index]);

            int LabelStep=Math.Max(1, (int)Math.Ceiling(Entries.Count/(double)MaxAxisLabels));

            for(int Index=0; Index<Points.Count; Index++)
            {

                Context.DrawEllipse(ChartPalette.SeriesBrush, null, Points[Index], PointRadius, PointRadius);

                if(Entries.Count<=MaxValueLabels)
                    ChartText.SetDrawn(Context, Entries[Index].ValueText, Points[Index].X, Points[Index].Y-14, ChartAlignment.Center);

                if(Index%LabelStep==0)
                    ChartText.SetDrawn(Context, Entries[Index].Label, Points[Index].X, Bottom+16, ChartAlignment.Center);

            }

        }// Draws the two horizontal lines, the joined points, the values (when there are few points) and some labels under the axis.

    }

}
