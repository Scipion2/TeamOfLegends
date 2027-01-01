// JSON options for Riot payloads: camelCase field names map to PascalCase properties, unknown fields are ignored.
using System;
using System.Text.Json;
using LolTeam.Contracts.Riot;

namespace LolTeam.Contracts.Json
{

    public static class RiotJson
    {

        public static JsonSerializerOptions Options { get; }=new JsonSerializerOptions
        {

            PropertyNamingPolicy=JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive=true,

        };

        public static MatchDto GetMatch(string Json)
        {

            MatchDto? Match=JsonSerializer.Deserialize<MatchDto>(Json, Options);

            return Match??throw new JsonException("The match JSON is empty.");

        }// Reads a match-v5 payload; throws JsonException when it is not a match.

    }

}
