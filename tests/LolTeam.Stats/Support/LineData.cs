// Builders of lines shared by the statistics tests.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Stats.Model;

namespace LolTeam.Stats.Tests.Support
{

    internal static class LineData
    {

        public static readonly DateTimeOffset Start=new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

        // Win, solo queue, middle lane, 8 / 2 / 10, 1800 seconds, team totals 30 kills, 60000 gold, 80000 damage.
        public static PlayerGameLine GetLine()
        {

            return new PlayerGameLine
            {

                MatchId="M1",
                GameStart=Start,
                QueueKind=QueueKind.SoloQueue,
                Puuid="p1",
                Position=GamePosition.Middle,
                ChampionId=103,
                ChampionName="Ahri",
                Win=true,
                Side=TeamSide.Blue,
                DurationSeconds=1800,
                Kills=8,
                Deaths=2,
                Assists=10,
                CreepScore=200,
                Gold=12000,
                DamageToChampions=20000,
                VisionScore=20,
                TeamKills=30,
                TeamGold=60000,
                TeamDamage=80000,

            };

        }// A typical winning line.

        public static List<PlayerGameLine> GetSampleLines()
        {

            PlayerGameLine First=GetLine();

            PlayerGameLine Second=First with
            {

                MatchId="M2",
                GameStart=Start.AddDays(4),
                QueueKind=QueueKind.Flex,
                Win=false,
                DurationSeconds=1200,
                Kills=2,
                Deaths=6,
                Assists=4,
                CreepScore=150,
                Gold=9000,
                DamageToChampions=10000,
                VisionScore=10,
                TeamKills=10,
                TeamGold=40000,
                TeamDamage=50000,

            };

            PlayerGameLine Third=First with
            {

                MatchId="M3",
                GameStart=Start.AddDays(9),
                Puuid="p2",
                Position=GamePosition.Top,
                ChampionId=86,
                ChampionName="Garen",
                IsSubstitute=true,
                Kills=4,
                Deaths=0,
                Assists=6,
                CreepScore=220,
                Gold=11000,
                DamageToChampions=15000,
                VisionScore=12,
                TeamKills=20,
                TeamGold=55000,
                TeamDamage=60000,

            };

            PlayerGameLine Remake=First with { MatchId="M4", GameStart=Start.AddDays(12), IsRemake=true, DurationSeconds=200, Puuid="p2" };

            return new List<PlayerGameLine> { First, Second, Third, Remake };

        }// Three real games (two players) and one remake.

    }

}
