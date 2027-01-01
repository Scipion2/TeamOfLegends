// Result of the closing of a vote: the team after the vote, and how the vote ended.
using System;
using LolTeam.Core.Model;

namespace LolTeam.Core.Rules
{

    public sealed record VoteResolution(Team Team, VoteOutcome Outcome);

}
