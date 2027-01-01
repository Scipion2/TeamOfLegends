// Predefined list of statistics.
using System;
using System.Collections.Generic;
using LolTeam.Stats.Aggregation;

namespace LolTeam.Stats.Catalog
{

    public static class StatCatalog
    {

        private static readonly List<StatDefinition> Definitions=new List<StatDefinition>
        {

            new StatDefinition("games", StatCategory.Results, "Stat.Games", StatFormat.Count, Stats=>Stats.Games),
            new StatDefinition("wins", StatCategory.Results, "Stat.Wins", StatFormat.Count, Stats=>Stats.Wins),
            new StatDefinition("losses", StatCategory.Results, "Stat.Losses", StatFormat.Count, Stats=>Stats.Losses),
            new StatDefinition("winRate", StatCategory.Results, "Stat.WinRate", StatFormat.Percentage, Stats=>Stats.WinRate),
            new StatDefinition("kda", StatCategory.Combat, "Stat.Kda", StatFormat.Fractional, Stats=>Stats.Kda),
            new StatDefinition("averageKills", StatCategory.Combat, "Stat.AverageKills", StatFormat.Fractional, Stats=>Stats.AverageKills),
            new StatDefinition("averageDeaths", StatCategory.Combat, "Stat.AverageDeaths", StatFormat.Fractional, Stats=>Stats.AverageDeaths),
            new StatDefinition("averageAssists", StatCategory.Combat, "Stat.AverageAssists", StatFormat.Fractional, Stats=>Stats.AverageAssists),
            new StatDefinition("killParticipation", StatCategory.Combat, "Stat.KillParticipation", StatFormat.Percentage, Stats=>Stats.KillParticipation),
            new StatDefinition("damagePerMinute", StatCategory.Combat, "Stat.DamagePerMinute", StatFormat.Fractional, Stats=>Stats.DamagePerMinute),
            new StatDefinition("damageShare", StatCategory.Combat, "Stat.DamageShare", StatFormat.Percentage, Stats=>Stats.DamageShare),
            new StatDefinition("creepScorePerMinute", StatCategory.Economy, "Stat.CreepScorePerMinute", StatFormat.Fractional, Stats=>Stats.CreepScorePerMinute),
            new StatDefinition("goldPerMinute", StatCategory.Economy, "Stat.GoldPerMinute", StatFormat.Fractional, Stats=>Stats.GoldPerMinute),
            new StatDefinition("goldShare", StatCategory.Economy, "Stat.GoldShare", StatFormat.Percentage, Stats=>Stats.GoldShare),
            new StatDefinition("visionScorePerMinute", StatCategory.Vision, "Stat.VisionScorePerMinute", StatFormat.Fractional, Stats=>Stats.VisionScorePerMinute),

        };

        public static IReadOnlyList<StatDefinition> GetAll()
        {

            return Definitions;

        }// Every predefined statistic, in display order.

        public static StatDefinition? GetById(string Id)
        {

            for(int Index=0; Index<Definitions.Count; Index++)
            {

                if(Definitions[Index].Id==Id)
                    return Definitions[Index];

            }

            return null;

        }// The statistic with this identifier, or null.

    }

}
