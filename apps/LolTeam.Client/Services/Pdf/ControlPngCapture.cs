// Takes a picture of a control (its full size, even the part hidden by a scroll bar) and returns it as PNG bytes.
using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace LolTeam.Client.Services.Pdf
{

    public static class ControlPngCapture
    {

        private const double DotsPerInch=192;// Twice the screen density, so that text stays sharp once the picture is scaled to the page.
        private const double DefaultDotsPerInch=96;

        public static byte[] GetPng(Control Target)
        {

            double Factor=DotsPerInch/DefaultDotsPerInch;
            int Width=Math.Max(1, (int)Math.Ceiling(Target.Bounds.Width*Factor));
            int Height=Math.Max(1, (int)Math.Ceiling(Target.Bounds.Height*Factor));

            // A panel with no background gets a white one during the capture: a transparent picture has half-transparent text edges that PDF readers draw too dark.
            Panel? Host=Target as Panel;
            IBrush? PreviousBackground=Host?.Background;

            if(Host is not null && PreviousBackground is null)
                Host.Background=Brushes.White;

            try
            {

                using RenderTargetBitmap Bitmap=new RenderTargetBitmap(new PixelSize(Width, Height), new Vector(DotsPerInch, DotsPerInch));

                Bitmap.Render(Target);

                using MemoryStream Output=new MemoryStream();

                Bitmap.Save(Output, PngBitmapEncoderOptions.Default);

                return Output.ToArray();

            }
            finally
            {

                if(Host is not null)
                    Host.Background=PreviousBackground;

            }

        }// PNG of the control as it is on the screen now (it must already be shown and laid out).

    }

}
