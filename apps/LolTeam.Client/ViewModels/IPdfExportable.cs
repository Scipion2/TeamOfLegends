// What a screen offers to the PDF export button: a label, a file name, a way to write the report and a status text.
using System;
using System.IO;

namespace LolTeam.Client.ViewModels
{

    public interface IPdfExportable
    {

        string ExportLabel { get; }// Text of the export button.

        string ExportStatus { get; }// Result of the last export ("saved", or the error), empty before any export.

        bool IsExportAvailable { get; }// False when the screen was built without a PDF writer (the button is hidden).

        string ExportDialogTitle { get; }// Title of the "save as" window.

        string ExportFileTypeName { get; }// Name of the file type in the "save as" window.

        string GetPdfFileName();// Suggested name of the file.

        bool SetPdfWritten(byte[] Png, Stream Output);// Writes the PDF with the picture of the results; false (and a status text) when it fails.

        void SetExportSaved(string FileName);// Shows that the file was saved.

        void SetExportFailed(string Message);// Shows why the file could not be written.

    }

}
