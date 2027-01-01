// State of the collection for the screen: the state, how many new games were stored, and the error message when it failed.
using System;

namespace LolTeam.Client.Services.Collection
{

    public sealed record CollectionStatus(CollectionState State, long NewMatches, string? Detail);

}
