// Tests of the server client against an HTTP server that lives in memory.
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Errors;
using LolTeam.Client.Services.Server;
using LolTeam.Client.Tests.Support;
using LolTeam.Contracts.Enums;
using LolTeam.Contracts.Riot;
using LolTeam.Contracts.Teams;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class ServerClientTests
    {

        private const string TokensA="{\"userId\":\"u1\",\"accessToken\":\"access-A\",\"refreshToken\":\"refresh-A\"}";
        private const string TokensB="{\"userId\":\"u1\",\"accessToken\":\"access-B\",\"refreshToken\":\"refresh-B\"}";
        private const string TeamJson="{\"id\":\"T1\",\"name\":\"Team\",\"createdAt\":\"2027-01-01T00:00:00+00:00\",\"captainPuuid\":null,\"members\":[],\"vacation\":{\"isActive\":false,\"cycleStartedAt\":null,\"periodEndsAt\":null,\"renewalCount\":0,\"lastEndedAt\":null},\"openVote\":null}";

        private readonly CancellationToken CancelToken=TestContext.Current.CancellationToken;

        private static ServerClient GetClient(FakeHttpHandler Handler, ServerSession Session, string Address="https://srv.example/api")
        {

            return new ServerClient(new HttpClient(Handler), ()=>Address, Session, (Delay, Token)=>Task.CompletedTask);

        }// A client on the fake network (retries do not wait).

        [Fact]
        public async Task SignInSendsTheCredentialsAndKeepsTheTokens()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, TokensA));
            ServerSession Session=new ServerSession();
            ServerClient Client=GetClient(Handler, Session);

            await Client.SetSignedInAsync("alice", "Secret-Password-1", CancelToken);

            Assert.True(Client.IsSignedIn);
            Assert.Equal("access-A", Session.AccessToken);
            Assert.Equal("u1", Session.UserId);
            Assert.Equal(HttpMethod.Post, Handler.Requests[0].Method);
            Assert.Equal("https://srv.example/api/auth/login", Handler.Requests[0].Uri.ToString());
            Assert.Contains("\"login\":\"alice\"", Handler.Requests[0].Body, StringComparison.Ordinal);
            Assert.Null(Handler.Requests[0].Authorization);

        }// Camel case JSON, no token yet, and the address gets its missing trailing slash.

        [Fact]
        public async Task RegistrationUsesItsOwnRoute()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, TokensA));
            ServerClient Client=GetClient(Handler, new ServerSession());

            await Client.SetRegisteredAsync("alice", "Secret-Password-1", CancelToken);

            Assert.EndsWith("/auth/register", Handler.Requests[0].Uri.AbsolutePath, StringComparison.Ordinal);
            Assert.True(Client.IsSignedIn);

        }// Registration signs in too.

        [Fact]
        public async Task LaterRequestsCarryTheBearerToken()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>Request.Uri.AbsolutePath.EndsWith("login", StringComparison.Ordinal) ? FakeHttpHandler.GetJson(HttpStatusCode.OK, TokensA) : FakeHttpHandler.GetJson(HttpStatusCode.OK, "[]"));
            ServerClient Client=GetClient(Handler, new ServerSession());

            await Client.SetSignedInAsync("alice", "Secret-Password-1", CancelToken);
            await Client.GetTeamAsync(CancelToken);

            Assert.Equal("Bearer access-A", Handler.Requests[1].Authorization);

        }// The token is read at each request.

        [Fact]
        public async Task NoTeamGivesNullAndTheFirstTeamIsTaken()
        {

            int Calls=0;
            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, ++Calls==1 ? "[]" : "["+TeamJson+"]"));
            ServerClient Client=GetClient(Handler, new ServerSession());

            Assert.Null(await Client.GetTeamAsync(CancelToken));

            TeamDto? Team=await Client.GetTeamAsync(CancelToken);

            Assert.Equal("T1", Team!.Id);
            Assert.Equal(HttpMethod.Get, Handler.Requests[0].Method);
            Assert.Equal("/api/teams", Handler.Requests[0].Uri.AbsolutePath);

        }// Version 0.1: one team per user.

        [Fact]
        public async Task ExpiredAccessTokenIsRefreshedOnceAndTheRequestRepeated()
        {

            ServerSession Session=new ServerSession();

            Session.SetTokens(new LolTeam.Contracts.Auth.AuthTokensResponse("u1", "access-A", "refresh-A"));

            FakeHttpHandler Handler=new FakeHttpHandler(Request =>
            {

                if(Request.Uri.AbsolutePath.EndsWith("auth/refresh", StringComparison.Ordinal))
                    return FakeHttpHandler.GetJson(HttpStatusCode.OK, TokensB);

                return Request.Authorization=="Bearer access-A" ? FakeHttpHandler.GetJson(HttpStatusCode.Unauthorized, "{\"code\":\"unauthorized\",\"message\":\"expired\"}") : FakeHttpHandler.GetJson(HttpStatusCode.OK, "[]");

            });

            ServerClient Client=GetClient(Handler, Session);

            Assert.Null(await Client.GetTeamAsync(CancelToken));
            Assert.Equal(3, Handler.Requests.Count);
            Assert.Contains("refresh-A", Handler.Requests[1].Body, StringComparison.Ordinal);
            Assert.Equal("Bearer access-B", Handler.Requests[2].Authorization);
            Assert.Equal("refresh-B", Session.RefreshToken);

        }// Request, refresh, request again.

        [Fact]
        public async Task RefusedRefreshSignsTheUserOut()
        {

            ServerSession Session=new ServerSession();

            Session.SetTokens(new LolTeam.Contracts.Auth.AuthTokensResponse("u1", "access-A", "refresh-A"));

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.Unauthorized, "{\"code\":\"invalidRefreshToken\",\"message\":\"nope\"}"));
            ServerClient Client=GetClient(Handler, Session);

            await Assert.ThrowsAsync<ApiException>(()=>Client.GetTeamAsync(CancelToken));

            Assert.False(Client.IsSignedIn);
            Assert.Equal(2, Handler.Requests.Count);

        }// No endless loop: one refresh attempt, then the session is cleared.

        [Fact]
        public async Task WrongPasswordIsNotRefreshedAndKeepsTheServerMessage()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.Unauthorized, "{\"code\":\"invalidCredentials\",\"message\":\"Wrong login or password\"}"));
            ServerClient Client=GetClient(Handler, new ServerSession());

            ApiException Failure=await Assert.ThrowsAsync<ApiException>(()=>Client.SetSignedInAsync("alice", "bad", CancelToken));

            Assert.Single(Handler.Requests);
            Assert.Equal("Wrong login or password", ServerClient.GetErrorMessage(Failure));
            Assert.False(Client.IsSignedIn);

        }// A 401 on login is an answer, not an expired token.

        [Fact]
        public void ErrorMessageFallsBackWhenTheBodyIsNotOurs()
        {

            ApiException Html=new ApiException("Bad gateway", HttpStatusCode.BadGateway, "<html>proxy error</html>", null, true);
            ApiException Empty=new ApiException("Timeout", null, null, null, true);

            Assert.Equal("Bad gateway", ServerClient.GetErrorMessage(Html));
            Assert.Equal("Timeout", ServerClient.GetErrorMessage(Empty));

        }// No crash on a proxy page.

        [Fact]
        public async Task MatchIdsQueryIsSentWithRiotStyleParameters()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, "[\"EUW1_1\",\"EUW1_2\"]"));
            ServerClient Client=GetClient(Handler, new ServerSession());
            MatchIdsQuery Query=new MatchIdsQuery("puuid-1", PlatformRoute.Euw1, new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2027, 1, 2, 0, 0, 0, TimeSpan.Zero), 440, 100, 100);

            IReadOnlyList<string> Identifiers=await Client.GetMatchIdsAsync(Query, CancelToken);

            Assert.Equal(new List<string> { "EUW1_1", "EUW1_2" }, Identifiers);

            string Url=Handler.Requests[0].Uri.Query;

            Assert.Equal("/api/riot/matches/ids", Handler.Requests[0].Uri.AbsolutePath);
            Assert.Contains("puuid=puuid-1", Url, StringComparison.Ordinal);
            Assert.Contains("platform=Euw1", Url, StringComparison.Ordinal);
            Assert.Contains("startTime=1798761600", Url, StringComparison.Ordinal);
            Assert.Contains("endTime=1798848000", Url, StringComparison.Ordinal);
            Assert.Contains("queue=440", Url, StringComparison.Ordinal);
            Assert.Contains("start=100", Url, StringComparison.Ordinal);
            Assert.Contains("count=100", Url, StringComparison.Ordinal);

        }// Times are in seconds, like Riot.

        [Fact]
        public async Task MatchIdsWithoutQueueOmitTheQueueParameter()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, "[]"));
            ServerClient Client=GetClient(Handler, new ServerSession());

            await Client.GetMatchIdsAsync(new MatchIdsQuery("p", PlatformRoute.Euw1, DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch, null, 0, 100), CancelToken);

            Assert.DoesNotContain("queue=", Handler.Requests[0].Uri.Query, StringComparison.Ordinal);

        }// All queues.

        [Fact]
        public async Task MatchJsonIsReturnedUntouched()
        {

            const string Raw="{\"metadata\":{\"matchId\":\"EUW1_1\"},  \"info\":{}}";
            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, Raw));
            ServerClient Client=GetClient(Handler, new ServerSession());

            Assert.Equal(Raw, await Client.GetMatchJsonAsync("EUW1_1", CancelToken));
            Assert.Equal("/api/riot/matches/EUW1_1", Handler.Requests[0].Uri.AbsolutePath);

        }// Stored as received, so lines can be rebuilt later.

        [Fact]
        public async Task AccountIsResolvedWithItsRiotIdInTheQuery()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, "{\"puuid\":\"abc\",\"gameName\":\"Some Name\",\"tagLine\":\"EUW\"}"));
            ServerClient Client=GetClient(Handler, new ServerSession());

            ResolveRiotIdResponse Account=await Client.GetAccountAsync("Some Name", "EUW", PlatformRoute.Euw1, CancelToken);

            Assert.Equal("abc", Account.Puuid);
            Assert.Contains("gameName=Some%20Name", Handler.Requests[0].Uri.Query, StringComparison.Ordinal);
            Assert.Contains("tagLine=EUW", Handler.Requests[0].Uri.Query, StringComparison.Ordinal);

        }// A space in a name is escaped.

        [Fact]
        public async Task SoloRankIsReadWithThePuuidAndPlatformInTheQuery()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, "{\"tier\":\"gold\",\"division\":2,\"leaguePoints\":55}"));
            ServerClient Client=GetClient(Handler, new ServerSession());

            SoloRankResponse Rank=await Client.GetSoloRankAsync("abc", PlatformRoute.Euw1, CancelToken);

            Assert.Equal(RankTier.Gold, Rank.Tier);
            Assert.Equal(2, Rank.Division);
            Assert.Equal(55, Rank.LeaguePoints);
            Assert.Equal("/api/riot/ranks/solo", Handler.Requests[0].Uri.AbsolutePath);
            Assert.Contains("puuid=abc", Handler.Requests[0].Uri.Query, StringComparison.Ordinal);
            Assert.Contains("platform=Euw1", Handler.Requests[0].Uri.Query, StringComparison.Ordinal);

        }// Tiers travel as text, whatever their case.

        [Fact]
        public async Task SlotIsSetWithPutAndClearedWithDelete()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, TeamJson));
            ServerClient Client=GetClient(Handler, new ServerSession());

            await Client.SetSlotAsync("T1", new SetSlotRequest("abc", "Name", "EUW", SlotKind.CoCoach, 1), CancelToken);
            await Client.SetSlotClearedAsync("T1", new ClearSlotRequest(SlotKind.Player, 0), CancelToken);

            Assert.Equal(HttpMethod.Put, Handler.Requests[0].Method);
            Assert.Equal("/api/teams/T1/slots", Handler.Requests[0].Uri.AbsolutePath);
            Assert.Contains("\"kind\":\"coCoach\"", Handler.Requests[0].Body, StringComparison.Ordinal);
            Assert.Equal(HttpMethod.Delete, Handler.Requests[1].Method);
            Assert.Contains("\"kind\":\"player\"", Handler.Requests[1].Body, StringComparison.Ordinal);

        }// Enumerations travel as camel case text.

        [Fact]
        public async Task TeamIsCreatedWithPost()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, TeamJson));
            ServerClient Client=GetClient(Handler, new ServerSession());

            TeamDto Team=await Client.SetTeamCreatedAsync("Team", CancelToken);

            Assert.Equal("T1", Team.Id);
            Assert.Equal(HttpMethod.Post, Handler.Requests[0].Method);
            Assert.Contains("\"name\":\"Team\"", Handler.Requests[0].Body, StringComparison.Ordinal);

        }// Creation.

        [Fact]
        public async Task SignOutForgetsTheTokensEvenWhenTheServerIsUnreachable()
        {

            ServerSession Session=new ServerSession();

            Session.SetTokens(new LolTeam.Contracts.Auth.AuthTokensResponse("u1", "access-A", "refresh-A"));

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.BadRequest, "{\"code\":\"validationFailed\",\"message\":\"x\"}"));
            ServerClient Client=GetClient(Handler, Session);

            await Client.SetSignedOutAsync(CancelToken);

            Assert.False(Client.IsSignedIn);
            Assert.Contains("refresh-A", Handler.Requests[0].Body, StringComparison.Ordinal);

        }// Signing out never fails for the user.

        [Theory]
        [InlineData("https://srv.example", true)]
        [InlineData("http://localhost:5000/", true)]
        [InlineData("  https://srv.example/api  ", true)]
        [InlineData("srv.example", false)]
        [InlineData("ftp://srv.example", false)]
        [InlineData("", false)]
        public void OnlyHttpAddressesAreValid(string Address, bool Expected)
        {

            Assert.Equal(Expected, ServerClient.GetIsValidAddress(Address));

        }// The screen checks the address before calling.

        [Fact]
        public async Task MissingAddressFailsBeforeAnyRequest()
        {

            FakeHttpHandler Handler=new FakeHttpHandler(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, "[]"));
            ServerClient Client=GetClient(Handler, new ServerSession(), "");

            await Assert.ThrowsAsync<InvalidOperationException>(()=>Client.GetTeamAsync(CancelToken));

            Assert.Empty(Handler.Requests);

        }// No request goes to a wrong place.

    }

}
