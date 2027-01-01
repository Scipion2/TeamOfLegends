// One player in one game (subset of Riot match-v5). Fields not listed here stay available in the raw JSON kept by the client.
using System;

namespace LolTeam.Contracts.Riot
{

    public sealed record ParticipantDto
    {

        public string Puuid { get; init; }=string.Empty;
        public string RiotIdGameName { get; init; }=string.Empty;
        public string RiotIdTagline { get; init; }=string.Empty;
        public int ChampionId { get; init; }
        public string ChampionName { get; init; }=string.Empty;

        // 100 (blue) or 200 (red).
        public int TeamId { get; init; }

        // TOP, JUNGLE, MIDDLE, BOTTOM, UTILITY, or empty when unknown.
        public string TeamPosition { get; init; }=string.Empty;
        public bool Win { get; init; }
        public bool GameEndedInEarlySurrender { get; init; }
        public int Kills { get; init; }
        public int Deaths { get; init; }
        public int Assists { get; init; }
        public int ChampLevel { get; init; }
        public int GoldEarned { get; init; }
        public int TotalMinionsKilled { get; init; }
        public int NeutralMinionsKilled { get; init; }
        public int TotalDamageDealtToChampions { get; init; }
        public int TotalDamageTaken { get; init; }
        public int DamageDealtToObjectives { get; init; }
        public int DamageDealtToTurrets { get; init; }
        public int VisionScore { get; init; }
        public int WardsPlaced { get; init; }
        public int WardsKilled { get; init; }
        public int VisionWardsBoughtInGame { get; init; }
        public int TimeCCingOthers { get; init; }
        public int Summoner1Id { get; init; }
        public int Summoner2Id { get; init; }
        public int Item0 { get; init; }
        public int Item1 { get; init; }
        public int Item2 { get; init; }
        public int Item3 { get; init; }
        public int Item4 { get; init; }
        public int Item5 { get; init; }
        public int Item6 { get; init; }
        public bool FirstBloodKill { get; init; }

        // Seconds played by this participant.
        public int TimePlayed { get; init; }

    }

}
