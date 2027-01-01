// Request to allow or forbid the collection of the member's solo queue games.
using System;

namespace LolTeam.Contracts.Teams
{

    public sealed record SetSoloQueueOptInRequest(bool IsOptIn);

}
