// General data of a game (subset of Riot match-v5).
using System;
using System.Collections.Generic;

namespace LolTeam.Contracts.Riot
{

    public sealed record MatchInfoDto
    {

        // Milliseconds since 1970-01-01 UTC.
        public long GameCreation { get; init; }

        // Seconds (Riot returns seconds for games since patch 11.20).
        public long GameDuration { get; init; }

        // Milliseconds since 1970-01-01 UTC.
        public long GameEndTimestamp { get; init; }
        public string GameMode { get; init; }=string.Empty;
        public string GameType { get; init; }=string.Empty;
        public string GameVersion { get; init; }=string.Empty;
        public int QueueId { get; init; }
        public int MapId { get; init; }
        public string PlatformId { get; init; }=string.Empty;
        public IReadOnlyList<ParticipantDto> Participants { get; init; }=Array.Empty<ParticipantDto>();
        public IReadOnlyList<MatchTeamDto> Teams { get; init; }=Array.Empty<MatchTeamDto>();

    }

}
