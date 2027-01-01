// Second structure: the opponents of each game (champion and solo queue rank) and the latest rank of each team member.
using System;

namespace LolTeam.Client.LocalData.Migrations
{

    internal sealed class Migration002 : IMigration
    {

        public int Version
        {

            get
            {

                return 2;

            }

        }// Second step.

        public string Script
        {

            get
            {

                return @"
CREATE TABLE match_opponents (
    match_id TEXT NOT NULL REFERENCES matches (match_id) ON DELETE CASCADE,
    slot INTEGER NOT NULL,
    position TEXT NOT NULL,
    champion_name TEXT NOT NULL,
    rank_tier TEXT NULL,
    rank_division INTEGER NULL,
    rank_league_points INTEGER NULL,
    rank_read_at INTEGER NULL,
    PRIMARY KEY (match_id, slot)
);

CREATE TABLE member_ranks (
    puuid TEXT NOT NULL PRIMARY KEY,
    tier TEXT NOT NULL,
    division INTEGER NOT NULL,
    league_points INTEGER NOT NULL,
    read_at INTEGER NOT NULL
);";

            }

        }// No identity is stored for the opponents: only what the statistics need. Dates are milliseconds since 1970 (UTC).

    }

}
