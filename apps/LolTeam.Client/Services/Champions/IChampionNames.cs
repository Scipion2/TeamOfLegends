// Gives the name a player sees for a champion, from the internal Riot name stored in the games.
using System;

namespace LolTeam.Client.Services.Champions
{

    public interface IChampionNames
    {

        string GetDisplayName(string ChampionName);// Name to show in the current language; the internal name itself when no other name is known.

    }

}
