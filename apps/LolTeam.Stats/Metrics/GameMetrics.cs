// Statistic formulas. A division by zero never throws: KDA is kills plus assists when there is no death, every other ratio is 0 when its divisor is 0.
using System;

namespace LolTeam.Stats.Metrics
{

    public static class GameMetrics
    {

        public static double GetKda(double Kills, double Deaths, double Assists)
        {

            return Deaths<=0 ? Kills+Assists : (Kills+Assists)/Deaths;

        }// (kills + assists) / deaths.

        public static double GetCreepScorePerMinute(double CreepScore, double DurationSeconds)
        {

            return GetPerMinute(CreepScore, DurationSeconds);

        }// Creep score per minute played.

        public static double GetGoldPerMinute(double Gold, double DurationSeconds)
        {

            return GetPerMinute(Gold, DurationSeconds);

        }// Gold per minute played.

        public static double GetDamagePerMinute(double Damage, double DurationSeconds)
        {

            return GetPerMinute(Damage, DurationSeconds);

        }// Damage to champions per minute played.

        public static double GetVisionScorePerMinute(double VisionScore, double DurationSeconds)
        {

            return GetPerMinute(VisionScore, DurationSeconds);

        }// Vision score per minute played.

        public static double GetKillParticipation(double Kills, double Assists, double TeamKills)
        {

            return GetShare(Kills+Assists, TeamKills);

        }// Share of the team kills the player took part in (0 to 1).

        public static double GetDamageShare(double Damage, double TeamDamage)
        {

            return GetShare(Damage, TeamDamage);

        }// Share of the team damage to champions (0 to 1).

        public static double GetGoldShare(double Gold, double TeamGold)
        {

            return GetShare(Gold, TeamGold);

        }// Share of the team gold (0 to 1).

        private static double GetPerMinute(double Amount, double DurationSeconds)
        {

            return DurationSeconds<=0 ? 0 : Amount/(DurationSeconds/60.0);

        }// Amount divided by the minutes played.

        private static double GetShare(double Part, double Total)
        {

            return Total<=0 ? 0 : Part/Total;

        }// Part divided by the total.

    }

}
