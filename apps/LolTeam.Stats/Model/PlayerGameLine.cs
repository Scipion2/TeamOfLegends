// One line per team player and per game: everything the statistics need, so that games never have to be parsed again.
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Stats.Model
{

    public sealed record PlayerGameLine
    {

        // Version of the way lines are built; when it changes, lines are rebuilt from the stored raw games.
        public int LinesVersion { get; init; }
        public string MatchId { get; init; }=string.Empty;
        public DateTimeOffset GameStart { get; init; }
        public QueueKind QueueKind { get; init; }
        public bool IsRemake { get; init; }
        public string Puuid { get; init; }=string.Empty;
        public GamePosition Position { get; init; }
        public int ChampionId { get; init; }

        // Internal name given by Riot in the game (for example MonkeyKing for Wukong); empty in lines built before version 2.
        public string ChampionName { get; init; }=string.Empty;
        public bool Win { get; init; }
        public TeamSide Side { get; init; }

        // True when the player was a substitute of the team in this game.
        public bool IsSubstitute { get; init; }
        public long DurationSeconds { get; init; }
        public int Kills { get; init; }
        public int Deaths { get; init; }
        public int Assists { get; init; }

        // Lane minions plus jungle monsters.
        public int CreepScore { get; init; }
        public int Gold { get; init; }
        public int DamageToChampions { get; init; }
        public int VisionScore { get; init; }

        // Totals of the five players of the team in this game (for shares and kill participation).
        public int TeamKills { get; init; }
        public int TeamGold { get; init; }
        public int TeamDamage { get; init; }

    }

}
