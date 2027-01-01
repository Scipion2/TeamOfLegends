// Tests of the conversions between exchanged objects and the business model.
using System;
using System.Collections.Generic;
using System.Text.Json;
using LolTeam.Contracts.Json;
using LolTeam.Contracts.Teams;
using LolTeam.Core.Mapping;
using LolTeam.Core.Model;
using LolTeam.Core.Rules;
using LolTeam.Core.Tests.Support;
using Xunit;

namespace LolTeam.Core.Tests
{

    public sealed class TeamMapperTests
    {

        [Fact]
        public void TeamWithVoteAndVacationSurvivesTheConversionBothWays()
        {

            Team Team=new VacationRules().SetVacationStarted(TestData.GetFullTeam(), "cap", TestData.Now).Value!;
            List<TeamMember> Members=new List<TeamMember>(Team.Members);

            Members[0]=Members[0] with { LastActiveAt=TestData.Now.AddDays(-30) };

            Team=Team with { Members=Members, Vacation=VacationState.None };
            Team=new VoteRules().SetVoteOpened(Team, "p1", "p2", TestData.Now).Value!;
            Team=new VoteRules().SetBallotCast(Team, "p3", true, TestData.Now).Value!;

            TeamDto Dto=TeamMapper.GetTeamDto(Team);
            TeamDto Back=TeamMapper.GetTeamDto(TeamMapper.GetTeam(Dto));

            Assert.Equal(JsonSerializer.Serialize(Dto, ApiJson.Options), JsonSerializer.Serialize(Back, ApiJson.Options));
            Assert.NotNull(Dto.OpenVote);
            Assert.Single(Dto.OpenVote.Ballots);

        }// Nothing is lost, vote and ballots included.

        [Fact]
        public void MemberWithoutASlotKeepsItNull()
        {

            Team Team=TestData.GetFullTeam();
            List<TeamMember> Members=new List<TeamMember>(Team.Members) { TestData.GetMember("free", null, 0) };

            TeamDto Dto=TeamMapper.GetTeamDto(Team with { Members=Members });

            Assert.Null(Dto.Members[^1].Slot);
            Assert.Null(TeamMapper.GetTeam(Dto).Members[^1].Slot);

        }// A member without a place.

    }

}
