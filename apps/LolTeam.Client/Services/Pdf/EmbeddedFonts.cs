// The fonts of the PDF export: Liberation Sans (SIL Open Font License) is embedded in the application, so that the PDF looks the same on every system.
using System;
using System.IO;
using System.Reflection;
using SkiaSharp;

namespace LolTeam.Client.Services.Pdf
{

    public static class EmbeddedFonts
    {

        private static readonly Lazy<SKTypeface> Regular=new Lazy<SKTypeface>(()=>GetLoaded("LiberationSans-Regular"));
        private static readonly Lazy<SKTypeface> Bold=new Lazy<SKTypeface>(()=>GetLoaded("LiberationSans-Bold"));

        public static SKTypeface GetRegular()
        {

            return Regular.Value;

        }// Regular face, loaded once and kept for the whole run.

        public static SKTypeface GetBold()
        {

            return Bold.Value;

        }// Bold face, loaded once and kept for the whole run.

        private static SKTypeface GetLoaded(string FaceName)
        {

            Assembly Current=typeof(EmbeddedFonts).Assembly;

            using Stream? Input=Current.GetManifestResourceStream("Fonts."+FaceName+".ttf");

            if(Input is null)
                throw new InvalidOperationException("The font "+FaceName+" is missing from the application resources.");

            SKTypeface? Face=SKTypeface.FromStream(Input);

            if(Face is null)
                throw new InvalidOperationException("The font "+FaceName+" could not be read.");

            return Face;

        }// Reads a font file from the resources of the application (the name is "Fonts.<file>").

    }

}
