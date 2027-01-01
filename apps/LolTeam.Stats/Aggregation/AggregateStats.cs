// Totals over a set of lines, and the statistics computed from them. Ratios use the totals (total kills + assists over total deaths), not the mean of each game.
using System;
using LolTeam.Stats.Metrics;

namespace LolTeam.Stats.Aggregation
{

    public sealed record AggregateStats
    {

        public int Games { get; init; }
        public int Wins { get; init; }
        public long DurationSeconds { get; init; }
        public long Kills { get; init; }
        public long Deaths { get; init; }
        public long Assists { get; init; }
        public long CreepScore { get; init; }
        public long Gold { get; init; }
        public long DamageToChampions { get; init; }
        public long VisionScore { get; init; }
        public long TeamKills { get; init; }
        public long TeamGold { get; init; }
        public long TeamDamage { get; init; }

        public int Losses
        {

            get
            {

                return Games-Wins;

            }

        }// Games minus wins.

        public double WinRate
        {

            get
            {

                return Games==0 ? 0 : (double)Wins/Games;

            }

        }// Wins over games (0 to 1).

        public double AverageKills
        {

            get
            {

                return Games==0 ? 0 : (double)Kills/Games;

            }

        }// Kills per game.

        public double AverageDeaths
        {

            get
            {

                return Games==0 ? 0 : (double)Deaths/Games;

            }

        }// Deaths per game.

        public double AverageAssists
        {

            get
            {

                return Games==0 ? 0 : (double)Assists/Games;

            }

        }// Assists per game.

        public double Kda
        {

            get
            {

                return GameMetrics.GetKda(Kills, Deaths, Assists);

            }

        }// Kills plus assists over deaths, on the totals.

        public double CreepScorePerMinute
        {

            get
            {

                return GameMetrics.GetCreepScorePerMinute(CreepScore, DurationSeconds);

            }

        }// Total creep score over total minutes.

        public double GoldPerMinute
        {

            get
            {

                return GameMetrics.GetGoldPerMinute(Gold, DurationSeconds);

            }

        }// Total gold over total minutes.

        public double DamagePerMinute
        {

            get
            {

                return GameMetrics.GetDamagePerMinute(DamageToChampions, DurationSeconds);

            }

        }// Total damage over total minutes.

        public double VisionScorePerMinute
        {

            get
            {

                return GameMetrics.GetVisionScorePerMinute(VisionScore, DurationSeconds);

            }

        }// Total vision score over total minutes.

        public double KillParticipation
        {

            get
            {

                return GameMetrics.GetKillParticipation(Kills, Assists, TeamKills);

            }

        }// Kills and assists over the team kills.

        public double DamageShare
        {

            get
            {

                return GameMetrics.GetDamageShare(DamageToChampions, TeamDamage);

            }

        }// Damage over the team damage.

        public double GoldShare
        {

            get
            {

                return GameMetrics.GetGoldShare(Gold, TeamGold);

            }

        }// Gold over the team gold.

    }

}
