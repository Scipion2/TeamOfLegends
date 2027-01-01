// What to collect: which team, which queues, where, and from when to when.
using System;
using System.Collections.Generic;
using LolTeam.Contracts.Enums;
using LolTeam.Core.Model;

namespace LolTeam.Client.Services.Collection
{

    // Both dates are included. LinesVersion is the version of the line format written with each game.
    public sealed record CollectionRequest(Team Team, IReadOnlySet<QueueKind> Kinds, PlatformRoute Platform, DateTimeOffset WindowStart, DateTimeOffset WindowEnd, int LinesVersion);

}
