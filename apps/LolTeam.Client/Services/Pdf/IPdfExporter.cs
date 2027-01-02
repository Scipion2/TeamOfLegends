// What the statistics screens need to save a report as a PDF file, without knowing which PDF library does it.
using System;
using System.IO;

namespace LolTeam.Client.Services.Pdf
{

    public interface IPdfExporter
    {

        void SetReportWritten(PdfReport Report, Stream Output);// Writes the report as a PDF into the stream (the stream stays open, the caller closes it).

    }

}
