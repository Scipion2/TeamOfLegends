// Compares the running version with the latest GitHub release of the project.
using System;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Abstractions;
using ApiConnector.Errors;
using ApiConnector.Model;

namespace LolTeam.Client.Services.Updates
{

    public sealed class UpdateChecker : IUpdateChecker
    {

        public const string LatestReleasePath="repos/Scipion2/TeamOfLegends/releases/latest";

        private readonly IApiClient Client;
        private readonly string CurrentVersion;

        public UpdateChecker(IApiClient Client, string CurrentVersion)
        {

            this.Client=Client;
            this.CurrentVersion=CurrentVersion;

        }// A client for the GitHub API (https://api.github.com/) and the version of the running application.

        public static bool GetIsNewer(string Latest, string Current)
        {

            Version? LatestVersion=GetVersion(Latest);
            Version? CurrentParsed=GetVersion(Current);

            return LatestVersion is not null && CurrentParsed is not null && LatestVersion>CurrentParsed;

        }// True when Latest is a higher version number than Current. A pre-release suffix ("-beta") is ignored; a value that is not a version gives false.

        private static Version? GetVersion(string Text)
        {

            string Trimmed=Text.Trim().TrimStart('v', 'V');
            int Dash=Trimmed.IndexOf('-', StringComparison.Ordinal);

            if(Dash>=0)
                Trimmed=Trimmed.Substring(0, Dash);

            return Version.TryParse(Trimmed, out Version? Parsed) ? Parsed : null;

        }// Reads "v1.2.3" or "1.2.3-beta" as a version; null when it is neither.

        public async Task<bool> GetIsUpdateAvailableAsync(CancellationToken CancelToken)
        {

            try
            {

                ApiRawResponse Response=await Client.GetRawAsync(new ApiRequest { Path=LatestReleasePath.Split('/') }, CancelToken);

                using JsonDocument Document=JsonDocument.Parse(Response.Body);

                if(Document.RootElement.ValueKind!=JsonValueKind.Object || !Document.RootElement.TryGetProperty("tag_name", out JsonElement Tag) || Tag.ValueKind!=JsonValueKind.String)
                    return false;

                return GetIsNewer(Tag.GetString()??string.Empty, CurrentVersion);

            }
            catch(ApiException Failure) when(Failure.StatusCode==HttpStatusCode.NotFound || Failure.StatusCode is null || Failure.IsTransient)
            {

                // No release yet, or GitHub unreachable: the dot simply stays off.
                return false;

            }
            catch(JsonException)
            {

                return false;

            }

        }// Reads tag_name of the latest release; every "cannot tell" case gives false.

    }

}
