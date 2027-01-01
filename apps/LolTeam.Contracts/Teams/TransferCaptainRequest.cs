// Request from the captain to hand the captaincy to another member.
using System;

namespace LolTeam.Contracts.Teams
{

    public sealed record TransferCaptainRequest(string NewCaptainPuuid);

}
