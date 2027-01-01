// Tests of the JSON options of the client/server API.
using System;
using System.Collections.Generic;
using System.Text.Json;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Json;
using LolTeam.Contracts.Routes;
using LolTeam.Contracts.Teams;
using Xunit;

namespace LolTeam.Contracts.Tests
{

    public sealed class ApiJsonTests
    {

        [Fact]
        public void EnumerationsTravelAsCamelCaseText()
        {

            string Json=JsonSerializer.Serialize(new SlotDto(SlotKind.CoCoach, 1), ApiJson.Options);

            Assert.Equal("{\"kind\":\"coCoach\",\"index\":1}", Json);
            Assert.Equal(SlotKind.CoCoach, JsonSerializer.Deserialize<SlotDto>(Json, ApiJson.Options)!.Kind);

        }// Readable and stable even if the enumeration order changes.

        [Fact]
        public void TeamSurvivesAJsonRoundTrip()
        {

            DateTimeOffset Moment=new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

            TeamDto Team=new TeamDto(
                "t1",
                "Les Tests",
                Moment,
                "p1",
                new List<TeamMemberDto> { new TeamMemberDto("p1", "Jean Michel", "EUW", new SlotDto(SlotKind.Player, 0), Moment, Moment, true) },
                new VacationStateDto(false, null, null, 0, null),
                new CaptainVoteDto("p2", "p3", Moment, Moment.AddDays(7), new List<string> { "p3" }, new List<BallotDto> { new BallotDto("p3", true, Moment) }));

            string Json=JsonSerializer.Serialize(Team, ApiJson.Options);
            TeamDto? Back=JsonSerializer.Deserialize<TeamDto>(Json, ApiJson.Options);

            Assert.NotNull(Back);
            Assert.Equal(Json, JsonSerializer.Serialize(Back, ApiJson.Options));

        }// Nothing is lost on the wire.

        [Fact]
        public void RoutesAreRelativeAndWithoutLeadingSlash()
        {

            Assert.Equal("auth/login", ApiRoutes.AuthLogin);
            Assert.Equal("teams/{id}/votes", ApiRoutes.TeamVotes);
            Assert.DoesNotContain("://", ApiRoutes.Teams, StringComparison.Ordinal);

        }// The client adds the base address.

    }

}
