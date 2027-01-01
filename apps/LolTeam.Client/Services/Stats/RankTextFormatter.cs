// Text of a solo queue rank: "Gold II - 45 LP", "Master - 234 LP", "Unranked" or "Unknown rank" when it was never read.
using System;
using LolTeam.Client.LocalData;
using LolTeam.Contracts.Enums;

namespace LolTeam.Client.Services.Stats
{

    public static class RankTextFormatter
    {

        private static readonly string[] RomanDivisions={ "I", "II", "III", "IV" };

        public static string GetText(StoredRank? Rank, ILocalizer Localizer)
        {

            if(Rank is null)
                return Localizer.GetText("Rank.Unknown");

            if(Rank.Tier==RankTier.Unranked)
                return Localizer.GetText("Rank.Unranked");

            string TierName=Localizer.GetText("Rank.Tier."+Rank.Tier);

            // Master and above have no division: only the points count.
            if(Rank.Tier>=RankTier.Master)
                return Localizer.GetText("Rank.Apex", TierName, Rank.LeaguePoints);

            if(Rank.Division<1 || Rank.Division>RomanDivisions.Length)
                return Localizer.GetText("Rank.Apex", TierName, Rank.LeaguePoints);

            return Localizer.GetText("Rank.Division", TierName, RomanDivisions[Rank.Division-1], Rank.LeaguePoints);

        }// The rank in the current language; a division outside 1 to 4 is left out instead of failing.

    }

}
