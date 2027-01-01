// Confidence interval of a win rate (Wilson score interval). A team plays few games, so a bare percentage can mislead.
using System;

namespace LolTeam.Stats.Aggregation
{

    public sealed record WinRateInterval(double Lower, double Upper)
    {

        public static WinRateInterval GetWilsonInterval(int Wins, int Games, double Confidence=0.95)
        {

            if(Games<0 || Wins<0 || Wins>Games)
                throw new ArgumentOutOfRangeException(nameof(Wins), "Wins must be between 0 and Games.");

            double Z=GetZ(Confidence);

            // Nothing is known without a game.
            if(Games==0)
                return new WinRateInterval(0, 1);

            double P=(double)Wins/Games;
            double ZSquared=Z*Z;
            double Denominator=1+(ZSquared/Games);
            double Center=(P+(ZSquared/(2.0*Games)))/Denominator;
            double Margin=Z*Math.Sqrt((P*(1-P)/Games)+(ZSquared/(4.0*Games*Games)))/Denominator;

            return new WinRateInterval(Math.Max(0, Center-Margin), Math.Min(1, Center+Margin));

        }// Interval of the true win rate, for a confidence of 90, 95 or 99 percent.

        private static double GetZ(double Confidence)
        {

            if(Confidence==0.90)
                return 1.6448536269514722;

            if(Confidence==0.95)
                return 1.959963984540054;

            if(Confidence==0.99)
                return 2.5758293035489004;

            throw new ArgumentOutOfRangeException(nameof(Confidence), "The confidence must be 0.90, 0.95 or 0.99.");

        }// Normal quantile of the supported confidence levels.

    }

}
