// How a team took part in a game: its side, the players who started, and the substitutes who played.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;

namespace LolTeam.Core.Games
{

    public sealed record TeamParticipation(TeamSide Side, IReadOnlyList<string> StarterPuuids, IReadOnlyList<string> SubstitutePuuids);

}
