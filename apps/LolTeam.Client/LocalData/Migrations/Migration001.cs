// First structure: the raw games, the statistic lines computed from them, and the checkpoints of the collection.
using System;

namespace LolTeam.Client.LocalData.Migrations
{

    internal sealed class Migration001 : IMigration
    {

        public int Version
        {

            get
            {

                return 1;

            }

        }// First step.

        public string Script
        {

            get
            {

                return @"
CREATE TABLE matches (
    match_id TEXT NOT NULL PRIMARY KEY,
    platform TEXT NOT NULL,
    game_start INTEGER NOT NULL,
    queue_id INTEGER NOT NULL,
    duration_seconds INTEGER NOT NULL,
    lines_version INTEGER NOT NULL,
    raw_json TEXT NOT NULL
);
CREATE INDEX matches_game_start ON matches (game_start);

CREATE TABLE game_lines (
    match_id TEXT NOT NULL REFERENCES matches (match_id) ON DELETE CASCADE,
    puuid TEXT NOT NULL,
    game_start INTEGER NOT NULL,
    line_json TEXT NOT NULL,
    PRIMARY KEY (match_id, puuid)
);
CREATE INDEX game_lines_game_start ON game_lines (game_start);

CREATE TABLE checkpoints (
    name TEXT NOT NULL PRIMARY KEY,
    token TEXT NOT NULL
);";

            }

        }// Tables and indexes. Game dates are stored as milliseconds since 1970 (UTC).

    }

}
