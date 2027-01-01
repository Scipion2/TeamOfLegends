// What the collection moves from the server to the database: a game and the lines built from it.
using System;
using System.Collections.Generic;
using LolTeam.Client.LocalData;
using LolTeam.Stats.Model;

namespace LolTeam.Client.Services.Collection
{

    public sealed record CollectedMatch(StoredMatch Match, IReadOnlyList<PlayerGameLine> Lines);

}
