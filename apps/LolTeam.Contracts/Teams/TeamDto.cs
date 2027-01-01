// A team as exchanged with the server.
using System;
using System.Collections.Generic;

namespace LolTeam.Contracts.Teams
{

    public sealed record TeamDto(string Id, string Name, DateTimeOffset CreatedAt, string? CaptainPuuid, IReadOnlyList<TeamMemberDto> Members, VacationStateDto Vacation, CaptainVoteDto? OpenVote);

}
