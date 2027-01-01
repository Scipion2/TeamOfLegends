// Maps a Riot platform (server) to the regional route used by the account and match endpoints.
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Core.Riot
{

    public static class RegionRouting
    {

        public static RegionalRoute GetRegionalRoute(PlatformRoute Platform)
        {

            switch(Platform)
            {

                case PlatformRoute.Na1:
                case PlatformRoute.Br1:
                case PlatformRoute.La1:
                case PlatformRoute.La2:
                    return RegionalRoute.Americas;

                case PlatformRoute.Kr:
                case PlatformRoute.Jp1:
                    return RegionalRoute.Asia;

                case PlatformRoute.Euw1:
                case PlatformRoute.Eun1:
                case PlatformRoute.Tr1:
                case PlatformRoute.Ru:
                case PlatformRoute.Me1:
                    return RegionalRoute.Europe;

                case PlatformRoute.Oc1:
                case PlatformRoute.Ph2:
                case PlatformRoute.Sg2:
                case PlatformRoute.Th2:
                case PlatformRoute.Tw2:
                case PlatformRoute.Vn2:
                    return RegionalRoute.Sea;

                default:
                    throw new ArgumentOutOfRangeException(nameof(Platform), Platform, "Unknown platform.");

            }

        }// Regional route of the platform.

    }

}
