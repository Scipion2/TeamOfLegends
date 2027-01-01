// A team. Immutable: every rule returns a modified copy.
using System;
using System.Collections.Generic;

namespace LolTeam.Core.Model
{

    public sealed record Team(string Id, string Name, DateTimeOffset CreatedAt, string? CaptainPuuid, IReadOnlyList<TeamMember> Members, VacationState Vacation, CaptainVote? OpenVote);

}
