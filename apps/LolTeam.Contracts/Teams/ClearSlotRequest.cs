// Request to empty a slot.
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Contracts.Teams
{

    public sealed record ClearSlotRequest(SlotKind Kind, int Index);

}
