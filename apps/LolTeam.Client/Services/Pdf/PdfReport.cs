// Everything the PDF export needs to write one report: the texts of the header and the picture of the results.
using System;
using System.Collections.Generic;

namespace LolTeam.Client.Services.Pdf
{

    public sealed record PdfReport
    {

        public string Title { get; init; }=string.Empty;// Title of the screen (for example "Global statistics").

        public string TeamName { get; init; }=string.Empty;// Name of the team, or an empty text when no team is loaded.

        public string DateText { get; init; }=string.Empty;// Date of the export, already formatted for the reader.

        public IReadOnlyList<string> FilterLines { get; init; }=Array.Empty<string>();// One line per active filter, written as real text in the PDF.

        public byte[] ImagePng { get; init; }=Array.Empty<byte>();// The results (cards, table or chart) as a PNG picture.

        public string FooterText { get; init; }=string.Empty;// Text at the bottom of every page (application name and version).

    }

}
