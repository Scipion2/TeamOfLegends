// A member of a team. Slot is null when the member belongs to the team without holding a place.
using System;

namespace LolTeam.Core.Model
{

    public sealed record TeamMember(string Puuid, string GameName, string TagLine, TeamSlot? Slot, DateTimeOffset JoinedAt, DateTimeOffset LastActiveAt, bool IsSoloQueueOptIn);

}
