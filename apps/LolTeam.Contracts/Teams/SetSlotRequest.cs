// Request to put a player (new or existing member) in a slot.
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Contracts.Teams
{

    public sealed record SetSlotRequest(string Puuid, string GameName, string TagLine, SlotKind Kind, int Index);

}
