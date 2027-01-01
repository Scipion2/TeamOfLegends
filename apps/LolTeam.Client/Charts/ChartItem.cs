// One entry of a chart: the text under or next to it, the number that sets its size, and the same number already written for display.
using System;

namespace LolTeam.Client.Charts
{

    public sealed record ChartItem(string Label, double Value, string ValueText);

}
