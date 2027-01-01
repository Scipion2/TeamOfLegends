// Converts the position text sent by Riot (TOP, JUNGLE, MIDDLE, BOTTOM, UTILITY) to a position.
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Core.Riot
{

    public static class PositionMapping
    {

        public static GamePosition GetPosition(string TeamPosition)
        {

            switch(TeamPosition.ToUpperInvariant())
            {

                case "TOP":
                    return GamePosition.Top;

                case "JUNGLE":
                    return GamePosition.Jungle;

                case "MIDDLE":
                case "MID":
                    return GamePosition.Middle;

                case "BOTTOM":
                case "BOT":
                    return GamePosition.Bottom;

                case "UTILITY":
                case "SUPPORT":
                    return GamePosition.Utility;

                default:
                    return GamePosition.Unknown;

            }

        }// Unknown or empty text gives Unknown.

    }

}
