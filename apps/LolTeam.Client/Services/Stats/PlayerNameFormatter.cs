// Name shown for a player in the statistics screens: the Riot ID of a team member, or the start of the identifier when the team is not known.
using System;
using System.Collections.Generic;

namespace LolTeam.Client.Services.Stats
{

    public static class PlayerNameFormatter
    {

        private const int MaxPuuidTextLength=8;

        public static string GetText(string Puuid, IReadOnlyDictionary<string, string> Names)
        {

            if(Names.TryGetValue(Puuid, out string? Name))
                return Name;

            return Puuid.Length<=MaxPuuidTextLength ? Puuid : Puuid.Substring(0, MaxPuuidTextLength);

        }// The Riot ID of a member, or the first characters of the identifier (when not signed in, the team is unknown).

    }

}
