// One queue known by the application: Riot identifier, kind and a human readable description.
using System;
using LolTeam.Contracts.Enums;

namespace LolTeam.Core.Games
{

    public sealed record QueueDefinition(int QueueId, QueueKind Kind, string Description);

}
