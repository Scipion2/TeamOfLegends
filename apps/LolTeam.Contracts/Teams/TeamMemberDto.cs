// A member of a team as exchanged with the server.
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Contracts.Teams
{

    public sealed record TeamMemberDto(string Puuid, string GameName, string TagLine, SlotDto? Slot, DateTimeOffset JoinedAt, DateTimeOffset LastActiveAt, bool IsSoloQueueOptIn);

}
