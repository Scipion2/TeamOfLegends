// Time limits of the collection of games: how far back to go when a team is created, and how long to keep data.
using System;

namespace LolTeam.Core.Games
{

    public static class CollectionPolicy
    {

        // A rank read at collection time describes the player's level at the time of the game only for recent games.
        public const int OpponentRankMaxAgeDays=7;

        public static DateTimeOffset GetBacklogStart(DateTimeOffset TeamCreatedAt)
        {

            return TeamCreatedAt.AddYears(-1);

        }// One year before the creation of the team.

        public static bool GetIsOpponentRankWanted(DateTimeOffset GameStart, DateTimeOffset Now)
        {

            return GameStart.AddDays(OpponentRankMaxAgeDays)>Now;

        }// True when the game is less than seven days old: the opponents' ranks are read for it.

        public static DateTimeOffset GetRetentionStart(DateTimeOffset Now, int Years)
        {

            if(Years<1)
                throw new ArgumentOutOfRangeException(nameof(Years), "The retention is at least one year.");

            return Now.AddYears(-Years);

        }// Games older than this date may be deleted.

    }

}
