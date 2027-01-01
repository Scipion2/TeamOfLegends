// A place in a team: kind and index inside the kind (0 based).
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Core.Model
{

    public sealed record TeamSlot(SlotKind Kind, int Index);

}
