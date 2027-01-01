// A place in a team: kind and index inside the kind (0 based).
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Contracts.Teams
{

    public sealed record SlotDto(SlotKind Kind, int Index);

}
