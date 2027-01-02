// What both statistics screens share to export their results as a PDF: the header texts, the file name and the call to the PDF writer.
using System;
using System.Globalization;
using System.IO;
using System.Text;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Pdf;

namespace LolTeam.Client.ViewModels
{

    public sealed class StatsPdfExport
    {

        private readonly IPdfExporter Exporter;
        private readonly ILocalizer Localizer;
        private readonly StatsFilterViewModel Filter;
        private readonly Func<string> GetTeamName;
        private readonly TimeProvider Clock;
        private readonly TimeZoneInfo Zone;

        public StatsPdfExport(IPdfExporter Exporter, ILocalizer Localizer, StatsFilterViewModel Filter, Func<string> GetTeamName, TimeProvider Clock, TimeZoneInfo Zone)
        {

            this.Exporter=Exporter;
            this.Localizer=Localizer;
            this.Filter=Filter;
            this.GetTeamName=GetTeamName;
            this.Clock=Clock;
            this.Zone=Zone;

        }// The PDF writer, the texts, the filters to print, the team name, the clock and the time zone of the dates.

        public string GetFileName(string Title)
        {

            StringBuilder Name=new StringBuilder(AppInfo.Name+" - "+Title+" - "+GetNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

            // Only letters, digits, spaces and . _ - are kept, so that the name is valid on every system.
            for(int Index=0; Index<Name.Length; Index++)
            {

                char Letter=Name[Index];

                if(!char.IsLetterOrDigit(Letter) && Letter!=' ' && Letter!='.' && Letter!='_' && Letter!='-')
                    Name[Index]='_';

            }

            return Name+".pdf";

        }// Suggested name of the file, for example "Team of Legends - Statistiques globales - 2027-01-02.pdf".

        public void SetWritten(string Title, byte[] Png, Stream Output)
        {

            PdfReport Report=new PdfReport
            {

                Title=Title,
                TeamName=GetTeamName(),
                DateText=GetNow().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                FilterLines=Filter.GetSummaryLines(),
                ImagePng=Png,
                FooterText=AppInfo.Name+" "+AppInfo.GetVersion(),

            };

            Exporter.SetReportWritten(Report, Output);

        }// Writes the report: the filters are real text, the results are the picture.

        private DateTime GetNow()
        {

            return TimeZoneInfo.ConvertTime(Clock.GetUtcNow(), Zone).DateTime;

        }// Current date and time in the chosen time zone.

    }

}
