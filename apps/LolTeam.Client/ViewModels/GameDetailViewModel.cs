// The detail of one game: the five players of the team with their numbers, and the five opponents with champion and rank.
using System;
using System.Collections.Generic;
using System.Globalization;
using LolTeam.Client.LocalData;
using LolTeam.Client.Services;
using LolTeam.Client.Services.Champions;
using LolTeam.Client.Services.Stats;
using LolTeam.Stats.Model;

namespace LolTeam.Client.ViewModels
{

    public sealed class GameDetailViewModel
    {

        public GameDetailViewModel(GameSummary Game, IReadOnlyList<StoredOpponent> Opponents, IReadOnlyDictionary<string, string> Names, ILocalizer Localizer, IChampionNames ChampionNameProvider, TimeZoneInfo Zone)
        {

            string Start=TimeZoneInfo.ConvertTime(Game.GameStart, Zone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

            Title=Localizer.GetText("Database.DetailTitle", Start);
            Summary=GameRowTextBuilder.GetSummaryText(Game, Localizer);
            TeamTitle=Localizer.GetText("Database.Team");
            OpponentsTitle=Localizer.GetText("Database.Opponents");
            NoOpponentsText=Opponents.Count==0 ? Localizer.GetText("Database.OpponentsNone") : string.Empty;
            PlayerHeader=Localizer.GetText("Database.ColPlayer");
            PositionHeader=Localizer.GetText("Database.ColPosition");
            ChampionHeader=Localizer.GetText("Database.ColChampion");
            KdaHeader=Localizer.GetText("Database.ColKda");
            RankHeader=Localizer.GetText("Database.ColRank");
            RankReadHeader=Localizer.GetText("Database.ColRankRead");

            List<GameDetailRowViewModel> TeamList=new List<GameDetailRowViewModel>();

            for(int Index=0; Index<Game.Lines.Count; Index++)
            {

                PlayerGameLine Line=Game.Lines[Index];

                TeamList.Add(new GameDetailRowViewModel(
                    PlayerNameFormatter.GetText(Line.Puuid, Names),
                    Localizer.GetText("Position."+Line.Position),
                    ChampionNameProvider.GetDisplayName(Line.ChampionName),
                    Line.Kills+" / "+Line.Deaths+" / "+Line.Assists,
                    Line.IsSubstitute ? Localizer.GetText("Database.Substitute") : string.Empty));

            }

            List<GameDetailRowViewModel> OpponentList=new List<GameDetailRowViewModel>();

            for(int Index=0; Index<Opponents.Count; Index++)
            {

                StoredOpponent Opponent=Opponents[Index];
                string ReadAt=Opponent.Rank is null ? string.Empty : TimeZoneInfo.ConvertTime(Opponent.Rank.ReadAt, Zone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                OpponentList.Add(new GameDetailRowViewModel(
                    string.Empty,
                    Localizer.GetText("Position."+Opponent.Position),
                    ChampionNameProvider.GetDisplayName(Opponent.ChampionName),
                    RankTextFormatter.GetText(Opponent.Rank, Localizer),
                    ReadAt));

            }

            Team=TeamList;
            OpponentRows=OpponentList;

        }// Built once from the game, its opponents, the names of the team members, the language and the time zone.

        public string Title { get; }

        public string Summary { get; }

        public string TeamTitle { get; }

        public string OpponentsTitle { get; }

        public string NoOpponentsText { get; }

        public string PlayerHeader { get; }

        public string PositionHeader { get; }

        public string ChampionHeader { get; }

        public string KdaHeader { get; }

        public string RankHeader { get; }

        public string RankReadHeader { get; }

        public IReadOnlyList<GameDetailRowViewModel> Team { get; }

        public IReadOnlyList<GameDetailRowViewModel> OpponentRows { get; }

    }

}
