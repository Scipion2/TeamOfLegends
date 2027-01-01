// Talks to the server through ApiConnector. On a 401 it refreshes the tokens once and repeats the request.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Auth;
using ApiConnector.Errors;
using ApiConnector.Http;
using ApiConnector.Model;
using ApiConnector.RateLimit;
using LolTeam.Contracts.Auth;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Json;
using LolTeam.Contracts.Riot;
using LolTeam.Contracts.Routes;
using LolTeam.Contracts.Teams;

namespace LolTeam.Client.Services.Server
{

    public sealed class ServerClient : IServerClient
    {

        private readonly HttpClient Http;
        private readonly Func<string> GetAddress;
        private readonly ServerSession Session;
        private readonly Func<TimeSpan, CancellationToken, Task>? DelayFunction;

        public ServerClient(HttpClient Http, Func<string> GetAddress, ServerSession Session, Func<TimeSpan, CancellationToken, Task>? DelayFunction=null)
        {

            this.Http=Http;
            this.GetAddress=GetAddress;
            this.Session=Session;
            this.DelayFunction=DelayFunction;

        }// The address is read at each request, so a change in the settings applies at once. DelayFunction is injectable for tests.

        public bool IsSignedIn
        {

            get
            {

                return Session.IsSignedIn;

            }

        }// True while a sign-in is active.

        public static bool GetIsValidAddress(string Address)
        {

            return Uri.TryCreate(Address.Trim(), UriKind.Absolute, out Uri? Parsed) && (Parsed.Scheme==Uri.UriSchemeHttp || Parsed.Scheme==Uri.UriSchemeHttps);

        }// True for an absolute http or https address.

        public static string GetErrorMessage(ApiException Failure)
        {

            if(Failure.RawBody is not null)
            {

                try
                {

                    ApiErrorResponse? Body=JsonSerializer.Deserialize<ApiErrorResponse>(Failure.RawBody, ApiJson.Options);

                    if(Body is not null && !string.IsNullOrWhiteSpace(Body.Message))
                        return Body.Message;

                }
                catch(JsonException)
                {

                    // The body is not one of ours (a proxy page, for example): the generic message is used.

                }

            }

            return Failure.Message;

        }// The message the server sent, or the generic one when the body is not a server error.

        public async Task SetSignedInAsync(string Login, string Password, CancellationToken CancelToken)
        {

            AuthTokensResponse Tokens=await GetSentAsync<AuthTokensResponse>(GetPost(ApiRoutes.AuthLogin, new LoginRequest(Login, Password)), false, CancelToken);

            Session.SetTokens(Tokens);

        }// Sends the credentials and keeps the tokens.

        public async Task SetRegisteredAsync(string Login, string Password, CancellationToken CancelToken)
        {

            AuthTokensResponse Tokens=await GetSentAsync<AuthTokensResponse>(GetPost(ApiRoutes.AuthRegister, new RegisterRequest(Login, Password)), false, CancelToken);

            Session.SetTokens(Tokens);

        }// Creates the account and keeps the tokens.

        public async Task SetSignedOutAsync(CancellationToken CancelToken)
        {

            string? Refresh=Session.RefreshToken;

            Session.SetCleared();

            if(Refresh is null)
                return;

            try
            {

                await GetClient().GetRawAsync(GetPost(ApiRoutes.AuthLogout, new LogoutRequest(Refresh)), CancelToken);

            }
            catch(ApiException)
            {

                // The user is signed out here whatever the server says; an unreachable server must not block that.

            }

        }// Forgets the tokens first, then tells the server.

        public async Task<ResolveRiotIdResponse> GetAccountAsync(string GameName, string TagLine, PlatformRoute Platform, CancellationToken CancelToken)
        {

            ApiRequest Request=new ApiRequest
            {

                Path=GetPath(ApiRoutes.RiotAccountByRiotId),
                Query=new Dictionary<string, string> { ["gameName"]=GameName, ["tagLine"]=TagLine, ["platform"]=Platform.ToString() },

            };

            return await GetSentAsync<ResolveRiotIdResponse>(Request, true, CancelToken);

        }// GET riot/account/by-riot-id?gameName=&tagLine=&platform=.

        public async Task<SoloRankResponse> GetSoloRankAsync(string Puuid, PlatformRoute Platform, CancellationToken CancelToken)
        {

            ApiRequest Request=new ApiRequest
            {

                Path=GetPath(ApiRoutes.RiotSoloRank),
                Query=new Dictionary<string, string> { ["puuid"]=Puuid, ["platform"]=Platform.ToString() },

            };

            return await GetSentAsync<SoloRankResponse>(Request, true, CancelToken);

        }// GET riot/ranks/solo?puuid=&platform=.

        public async Task<IReadOnlyList<string>> GetMatchIdsAsync(MatchIdsQuery Query, CancellationToken CancelToken)
        {

            Dictionary<string, string> Parameters=new Dictionary<string, string>
            {

                ["puuid"]=Query.Puuid,
                ["platform"]=Query.Platform.ToString(),
                ["startTime"]=Query.StartTime.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
                ["endTime"]=Query.EndTime.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
                ["start"]=Query.StartIndex.ToString(CultureInfo.InvariantCulture),
                ["count"]=Query.Count.ToString(CultureInfo.InvariantCulture),

            };

            if(Query.QueueId is not null)
                Parameters["queue"]=Query.QueueId.Value.ToString(CultureInfo.InvariantCulture);

            List<string> Identifiers=await GetSentAsync<List<string>>(new ApiRequest { Path=GetPath(ApiRoutes.RiotMatchIds), Query=Parameters }, true, CancelToken);

            return Identifiers;

        }// GET riot/matches/ids?puuid=&platform=&startTime=&endTime=&start=&count=[&queue=]; times are in seconds.

        public async Task<string> GetMatchJsonAsync(string MatchId, CancellationToken CancelToken)
        {

            ApiRequest Request=new ApiRequest { Path=GetPath(ApiRoutes.RiotMatch.Replace("{matchId}", MatchId, StringComparison.Ordinal)) };

            ApiRawResponse Response=await GetRawSentAsync(Request, true, CancelToken);

            return Response.Body;

        }// GET riot/matches/{matchId}; the body is kept as text.

        public async Task<TeamDto?> GetTeamAsync(CancellationToken CancelToken)
        {

            List<TeamDto> Teams=await GetSentAsync<List<TeamDto>>(new ApiRequest { Path=GetPath(ApiRoutes.Teams) }, true, CancelToken);

            return Teams.Count==0 ? null : Teams[0];

        }// GET teams returns the teams of the user; version 0.1 has one team per user, so the first one is taken.

        public async Task<TeamDto> SetTeamCreatedAsync(string Name, CancellationToken CancelToken)
        {

            return await GetSentAsync<TeamDto>(GetPost(ApiRoutes.Teams, new CreateTeamRequest(Name)), true, CancelToken);

        }// POST teams.

        public async Task<TeamDto> SetSlotAsync(string TeamId, SetSlotRequest Request, CancellationToken CancelToken)
        {

            return await GetSentAsync<TeamDto>(new ApiRequest { Method=HttpMethod.Put, Path=GetPath(GetTeamPath(ApiRoutes.TeamSlots, TeamId)), Body=Request }, true, CancelToken);

        }// PUT teams/{id}/slots.

        public async Task<TeamDto> SetSlotClearedAsync(string TeamId, ClearSlotRequest Request, CancellationToken CancelToken)
        {

            return await GetSentAsync<TeamDto>(new ApiRequest { Method=HttpMethod.Delete, Path=GetPath(GetTeamPath(ApiRoutes.TeamSlots, TeamId)), Body=Request }, true, CancelToken);

        }// DELETE teams/{id}/slots with the slot in the body.

        private static string GetTeamPath(string Route, string TeamId)
        {

            return Route.Replace("{id}", TeamId, StringComparison.Ordinal);

        }// Puts the team identifier in a route.

        private static List<string> GetPath(string Route)
        {

            return new List<string>(Route.Split('/', StringSplitOptions.RemoveEmptyEntries));

        }// Splits a route into segments (each one is escaped when the URL is built).

        private static ApiRequest GetPost(string Route, object Body)
        {

            return new ApiRequest { Method=HttpMethod.Post, Path=GetPath(Route), Body=Body };

        }// A POST request with a JSON body.

        private ApiClient GetClient()
        {

            string Address=GetAddress().Trim();

            if(!GetIsValidAddress(Address))
                throw new InvalidOperationException("The server address is missing or invalid.");

            // A trailing slash makes the paths append to the address instead of replacing its last segment.
            Uri BaseAddress=new Uri(Address.EndsWith('/') ? Address : Address+"/");

            ApiClientOptions Options=new ApiClientOptions
            {

                BaseAddress=BaseAddress,
                JsonOptions=ApiJson.Options,
                UserAgent="TeamOfLegends/"+AppInfo.GetVersion(),

            };

            return new ApiClient(Http, Options, new BearerTokenAuthenticator(CancelToken=>Task.FromResult(Session.AccessToken)), new NoRateLimiter(), DelayFunction);

        }// An API client for the current address and tokens.

        private async Task<T> GetSentAsync<T>(ApiRequest Request, bool CanRefresh, CancellationToken CancelToken)
        {

            try
            {

                ApiResponse<T> Response=await GetClient().SendAsync<T>(Request, CancelToken);

                return Response.Value??throw new InvalidOperationException("The server answered with an empty body.");

            }
            catch(ApiException Failure) when(CanRefresh && Failure.StatusCode==HttpStatusCode.Unauthorized && Session.RefreshToken is not null)
            {

                await SetRefreshedAsync(CancelToken);

                ApiResponse<T> Response=await GetClient().SendAsync<T>(Request, CancelToken);

                return Response.Value??throw new InvalidOperationException("The server answered with an empty body.");

            }

        }// Sends a request; after a 401 the tokens are refreshed and the request is sent once more.

        private async Task<ApiRawResponse> GetRawSentAsync(ApiRequest Request, bool CanRefresh, CancellationToken CancelToken)
        {

            try
            {

                return await GetClient().GetRawAsync(Request, CancelToken);

            }
            catch(ApiException Failure) when(CanRefresh && Failure.StatusCode==HttpStatusCode.Unauthorized && Session.RefreshToken is not null)
            {

                await SetRefreshedAsync(CancelToken);

                return await GetClient().GetRawAsync(Request, CancelToken);

            }

        }// Same as GetSentAsync for a raw text body.

        private async Task SetRefreshedAsync(CancellationToken CancelToken)
        {

            try
            {

                ApiResponse<AuthTokensResponse> Response=await GetClient().SendAsync<AuthTokensResponse>(GetPost(ApiRoutes.AuthRefresh, new RefreshRequest(Session.RefreshToken??string.Empty)), CancelToken);

                if(Response.Value is null)
                    throw new InvalidOperationException("The server answered with an empty body.");

                Session.SetTokens(Response.Value);

            }
            catch(ApiException)
            {

                // The refresh token is no longer valid: the user has to sign in again.
                Session.SetCleared();

                throw;

            }

        }// Exchanges the refresh token for new tokens; on refusal the session is cleared.

    }

}
