// One line of the list of games: when, queue, result, length and the champions played by the team.
using System;

namespace LolTeam.Client.ViewModels
{

    public sealed class GameRowViewModel
    {

        public GameRowViewModel(string MatchId, string DateText, string QueueText, string ResultText, bool IsWin, string DurationText, string ChampionsText)
        {

            this.MatchId=MatchId;
            this.DateText=DateText;
            this.QueueText=QueueText;
            this.ResultText=ResultText;
            this.IsWin=IsWin;
            this.DurationText=DurationText;
            this.ChampionsText=ChampionsText;

        }// The identifier and the texts, already in the current language.

        public string MatchId { get; }

        public string DateText { get; }

        public string QueueText { get; }

        public string ResultText { get; }

        public bool IsWin { get; }

        public string DurationText { get; }

        public string ChampionsText { get; }

    }

}
