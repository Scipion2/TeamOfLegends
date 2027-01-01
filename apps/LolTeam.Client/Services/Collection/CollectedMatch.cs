// What the collection moves from the server to the database: a game, the lines built from it and its opponents (empty for solo queue games and for games without a full team side).
using System;
using System.Collections.Generic;
using LolTeam.Client.LocalData;
using LolTeam.Stats.Model;

namespace LolTeam.Client.Services.Collection
{

    public sealed record CollectedMatch(StoredMatch Match, IReadOnlyList<PlayerGameLine> Lines, IReadOnlyList<StoredOpponent> Opponents);

}
