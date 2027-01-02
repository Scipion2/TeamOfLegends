// Gives PDFsharp the fonts it needs: outside Windows it finds none by itself, so Liberation Sans (SIL Open Font License) is embedded in the application.
using System;
using System.IO;
using System.Reflection;
using PdfSharp.Fonts;

namespace LolTeam.Client.Services.Pdf
{

    public sealed class EmbeddedFontResolver : IFontResolver
    {

        public const string EmbeddedFamilyName="Liberation Sans";// The only family of the reports.

        private const string RegularFace="LiberationSans-Regular";
        private const string BoldFace="LiberationSans-Bold";

        private static readonly object Lock=new object();
        private static bool IsInstalled;

        public static void SetInstalled()
        {

            lock(Lock)
            {

                if(IsInstalled)
                    return;

                // PDFsharp refuses a resolver once a font has been used, so it is set only once and before any drawing.
                GlobalFontSettings.FontResolver=new EmbeddedFontResolver();
                IsInstalled=true;

            }

        }// Makes PDFsharp use the embedded fonts; can be called many times.

        public FontResolverInfo? ResolveTypeface(string FamilyName, bool IsBold, bool IsItalic)
        {

            // Any family asked for is answered with Liberation Sans: a missing font would make the export fail.
            return new FontResolverInfo(IsBold ? BoldFace : RegularFace);

        }// Chooses the regular or the bold face (no italic face is embedded).

        public byte[]? GetFont(string FaceName)
        {

            Assembly Current=typeof(EmbeddedFontResolver).Assembly;

            using Stream? Input=Current.GetManifestResourceStream("Fonts."+FaceName+".ttf");

            if(Input is null)
                return null;

            using MemoryStream Copy=new MemoryStream();

            Input.CopyTo(Copy);

            return Copy.ToArray();

        }// The bytes of the font file, read from the resources of the application.

    }

}
