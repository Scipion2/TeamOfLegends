// The exceptions of one language: internal Riot names that are written differently on screen (champions whose name is the same are not listed).
using System;
using System.Collections.Generic;

namespace LolTeam.Client.Services.Champions
{

    public sealed record ChampionNameTable(string Version, Dictionary<string, string> Names);// Version of the game data the table comes from (empty when written by hand), and internal name -> display name.

}
