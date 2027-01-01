// The part of the PDF export that needs the window: the "save as" dialog and the picture of the results on the screen.
using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using LolTeam.Client.Services.Pdf;
using LolTeam.Client.ViewModels;

namespace LolTeam.Client.Views
{

    public static class PdfExportAction
    {

        public static async Task SetExportedAsync(Control Anchor, Control Results, IPdfExportable Source)
        {

            TopLevel? Window=TopLevel.GetTopLevel(Anchor);

            if(Window is null)
                return;

            // The picture is taken first: it shows what the user saw when clicking, not what is on screen after the dialog.
            byte[] Png=ControlPngCapture.GetPng(Results);

            FilePickerFileType PdfType=new FilePickerFileType(Source.ExportFileTypeName)
            {

                Patterns=new[] { "*.pdf" },
                MimeTypes=new[] { "application/pdf" },

            };

            IStorageFile? File=await Window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {

                Title=Source.ExportDialogTitle,
                SuggestedFileName=Source.GetPdfFileName(),
                DefaultExtension="pdf",
                FileTypeChoices=new[] { PdfType },

            });

            if(File is null)
                return;

            try
            {

                using Stream Output=await File.OpenWriteAsync();

                // An existing file is overwritten from its start, so a shorter report leaves no old bytes at the end.
                Output.SetLength(0);

                if(Source.SetPdfWritten(Png, Output))
                    Source.SetExportSaved(File.Name);

            }
            catch(Exception Error) when(Error is IOException || Error is UnauthorizedAccessException || Error is NotSupportedException)
            {

                Source.SetExportFailed(Error.Message);

            }

        }// Takes the picture, asks where to save, writes the PDF; a cancelled dialog does nothing.

    }

}
