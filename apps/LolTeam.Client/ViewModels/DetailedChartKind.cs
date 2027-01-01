// The charts the detailed statistics screen can draw.
using System;

namespace LolTeam.Client.ViewModels
{

    public enum DetailedChartKind
    {

        // One bar per player, for the chosen statistic.
        BarsByPlayer,

        // One point per week, for the chosen statistic.
        LineOverTime,

        // One bar per champion (the most played ones), for the chosen statistic.
        BarsByChampion,

        // Share of the games played with each champion.
        PieByChampion,

        // Share of the games played by each player.
        PieByPlayer,

    }

}
