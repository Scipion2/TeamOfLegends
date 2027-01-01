// Turns a statistic value into the text shown on screen, in the number style of the current language.
using System;
using System.Globalization;
using LolTeam.Stats.Catalog;

namespace LolTeam.Client.Services.Stats
{

    public static class StatTextFormatter
    {

        public static string GetText(double Value, StatFormat Format, string Language)
        {

            CultureInfo Culture=CultureInfo.GetCultureInfo(Language);

            if(Format==StatFormat.Count)
                return Value.ToString("N0", Culture);

            if(Format==StatFormat.Percentage)
                return (Value*100).ToString("0.0", Culture)+" %";

            return Value.ToString("0.00", Culture);

        }// Count: 1,234 ; fractional: 2.35 ; percentage: 54.2 % (the value of a percentage is a ratio from 0 to 1).

    }

}
