// JSON options of the client/server API: camelCase, enumerations as text, unknown fields ignored.
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LolTeam.Contracts.Json
{

    public static class ApiJson
    {

        public static JsonSerializerOptions Options { get; }=GetOptions();

        private static JsonSerializerOptions GetOptions()
        {

            JsonSerializerOptions Created=new JsonSerializerOptions(JsonSerializerDefaults.Web);

            Created.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));

            return Created;

        }// Web defaults (camelCase, case-insensitive) plus text enumerations.

    }

}
