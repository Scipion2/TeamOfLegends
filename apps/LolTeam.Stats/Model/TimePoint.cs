// One point of a statistic over time: the first day of a week, the value computed on that week and the number of games behind it.
using System;

namespace LolTeam.Stats.Model
{

    public sealed record TimePoint(DateTime WeekStart, double Value, int Games);

}
