// Result of the resolution of a Riot ID (name and tag) into a PUUID.
using System;

namespace LolTeam.Contracts.Riot
{

    public sealed record ResolveRiotIdResponse(string Puuid, string GameName, string TagLine);

}
