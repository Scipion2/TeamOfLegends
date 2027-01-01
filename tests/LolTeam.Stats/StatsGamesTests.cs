// Tests of the list of games: grouping by game, order, and the rule "a game is kept when one of its lines passes the filter".
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Aggregation;
using LolTeam.Stats.Filters;
using LolTeam.Stats.Model;
using LolTeam.Stats.Tests.Support;
using Xunit;

namespace LolTeam.Stats.Tests
{

    public sealed class StatsGamesTests
    {

        private readonly StatsGames Games=new StatsGames();

        // Game A (day 0): players p1 (middle) and p2 (top). Game B (day 2, lost): p1 only. Game C (day 1, remake): p3.
        private static List<PlayerGameLine> GetLines()
        {

            PlayerGameLine Base=LineData.GetLine();

            return new List<PlayerGameLine>
            {

                Base with { MatchId="A", Puuid="p1", Position=GamePosition.Middle, ChampionName="Ahri" },
                Base with { MatchId="A", Puuid="p2", Position=GamePosition.Top, ChampionName="Garen" },
                Base with { MatchId="B", GameStart=LineData.Start.AddDays(2), Puuid="p1", Position=GamePosition.Middle, ChampionName="Ahri", Win=false },
                Base with { MatchId="C", GameStart=LineData.Start.AddDays(1), Puuid="p3", Position=GamePosition.Bottom, ChampionName="Jinx", IsRemake=true },

            };

        }// Three games, one of them a remake.

        [Fact]
        public void GamesAreGroupedAndListedNewestFirst()
        {

            IReadOnlyList<GameSummary> Result=Games.GetGames(GetLines(), new StatsFilter());

            Assert.Equal(2, Result.Count);
            Assert.Equal("B", Result[0].MatchId);
            Assert.Equal("A", Result[1].MatchId);
            Assert.False(Result[0].Win);
            Assert.Equal(1800, Result[1].DurationSeconds);

        }// The remake is hidden by default; the others come newest first.

        [Fact]
        public void LinesOfAGameAreInLineupOrder()
        {

            IReadOnlyList<GameSummary> Result=Games.GetGames(GetLines(), new StatsFilter());

            Assert.Equal(2, Result[1].Lines.Count);
            Assert.Equal(GamePosition.Top, Result[1].Lines[0].Position);
            Assert.Equal(GamePosition.Middle, Result[1].Lines[1].Position);

        }// Top first, then jungle, middle, bottom, support.

        [Fact]
        public void RemakesAppearWhenAsked()
        {

            IReadOnlyList<GameSummary> Result=Games.GetGames(GetLines(), new StatsFilter { IncludeRemakes=true });

            Assert.Equal(3, Result.Count);
            Assert.Equal("C", Result[1].MatchId);
            Assert.True(Result[1].IsRemake);

        }// With remakes counted the three games are there, in date order.

        [Fact]
        public void GameIsKeptWhenOneLinePassesAndKeepsAllItsLines()
        {

            IReadOnlyList<GameSummary> Result=Games.GetGames(GetLines(), new StatsFilter { Puuids=new HashSet<string> { "p2" } });

            Assert.Single(Result);
            Assert.Equal("A", Result[0].MatchId);
            Assert.Equal(2, Result[0].Lines.Count);

        }// Filtering on p2 keeps game A, and game A still shows p1 as well.

        [Fact]
        public void PeriodLimitsAreIncluded()
        {

            IReadOnlyList<GameSummary> Result=Games.GetGames(GetLines(), new StatsFilter { From=LineData.Start.AddDays(2), To=LineData.Start.AddDays(2) });

            Assert.Single(Result);
            Assert.Equal("B", Result[0].MatchId);

        }// A game exactly on the first or last second is kept.

        [Fact]
        public void NoLinesGiveNoGames()
        {

            Assert.Empty(Games.GetGames(new List<PlayerGameLine>(), new StatsFilter()));

        }// An empty database gives an empty list.

        [Fact]
        public void SameStartTimeIsOrderedByIdentifier()
        {

            PlayerGameLine Base=LineData.GetLine();
            List<PlayerGameLine> Lines=new List<PlayerGameLine> { Base with { MatchId="Z" }, Base with { MatchId="Y", Puuid="p2" } };

            IReadOnlyList<GameSummary> Result=Games.GetGames(Lines, new StatsFilter());

            Assert.Equal("Y", Result[0].MatchId);
            Assert.Equal("Z", Result[1].MatchId);

        }// Two games at the same second come in a stable order.

    }

}
