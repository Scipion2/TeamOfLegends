// One vote cast in a captain vote: yes or no to the candidate.
using System;

namespace LolTeam.Core.Model
{

    public sealed record Ballot(string VoterPuuid, bool IsYes, DateTimeOffset CastAt);

}
