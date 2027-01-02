// One line of the detail of a game: a player of the team or an opponent, with the same columns for both (unused ones are empty).
using System;

namespace LolTeam.Client.ViewModels
{

    public sealed class GameDetailRowViewModel
    {

        public GameDetailRowViewModel(string PlayerText, string PositionText, string ChampionText, string ResultText, string NoteText)
        {

            this.PlayerText=PlayerText;
            this.PositionText=PositionText;
            this.ChampionText=ChampionText;
            this.ResultText=ResultText;
            this.NoteText=NoteText;

        }// The name (empty for an opponent), the position, the champion, the numbers (kills / deaths / assists or the rank) and a note (substitute, or the date the rank was read).

        public string PlayerText { get; }

        public string PositionText { get; }

        public string ChampionText { get; }

        public string ResultText { get; }

        public string NoteText { get; }

    }

}
