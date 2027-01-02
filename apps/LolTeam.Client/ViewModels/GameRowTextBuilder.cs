// Texts shared by the list and the detail of a game: queue name, result, length.
using System;
using System.Globalization;
using LolTeam.Client.Services;
using LolTeam.Stats.Model;

namespace LolTeam.Client.ViewModels
{

    public static class GameRowTextBuilder
    {

        public static string GetQueueText(GameSummary Game, ILocalizer Localizer)
        {

            return Localizer.GetText("Settings.Queue."+Game.QueueKind);

        }// Name of the queue in the current language.

        public static string GetResultText(GameSummary Game, ILocalizer Localizer)
        {

            if(Game.IsRemake)
                return Localizer.GetText("Database.Remake");

            return Localizer.GetText(Game.Win ? "Database.Win" : "Database.Loss");

        }// Victory, defeat, or remake (a remake has no winner worth showing).

        public static string GetDurationText(long Seconds)
        {

            long Minutes=Seconds/60;

            return Minutes.ToString(CultureInfo.InvariantCulture)+":"+(Seconds%60).ToString("00", CultureInfo.InvariantCulture);

        }// Length as minutes and seconds, for example 32:07.

        public static string GetSummaryText(GameSummary Game, ILocalizer Localizer)
        {

            return GetQueueText(Game, Localizer)+" - "+GetResultText(Game, Localizer)+" - "+GetDurationText(Game.DurationSeconds);

        }// One line: queue, result and length.

    }

}
