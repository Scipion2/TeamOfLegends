// One vote cast in a captain vote.
using System;

namespace LolTeam.Contracts.Teams
{

    public sealed record BallotDto(string VoterPuuid, bool IsYes, DateTimeOffset CastAt);

}
