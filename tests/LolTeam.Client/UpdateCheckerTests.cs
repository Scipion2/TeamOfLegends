// Tests of the update check, with a fake GitHub.
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Auth;
using ApiConnector.Http;
using ApiConnector.Model;
using ApiConnector.RateLimit;
using LolTeam.Client.Services.Updates;
using LolTeam.Client.Tests.Support;
using Xunit;

namespace LolTeam.Client.Tests
{

    public sealed class UpdateCheckerTests
    {

        private readonly CancellationToken CancelToken=TestContext.Current.CancellationToken;

        private static UpdateChecker GetChecker(Func<FakeHttpHandler.Sent, HttpResponseMessage> Respond, string Current, out FakeHttpHandler Handler)
        {

            Handler=new FakeHttpHandler(Respond);

            ApiClient Client=new ApiClient(new HttpClient(Handler), new ApiClientOptions { BaseAddress=new Uri("https://api.github.com/"), MaxRetries=0 }, new NoAuthenticator(), new NoRateLimiter(), (Delay, Token)=>Task.CompletedTask);

            return new UpdateChecker(Client, Current);

        }// A checker on a fake network.

        [Theory]
        [InlineData("v0.2.0", "0.1.0", true)]
        [InlineData("0.1.1", "0.1.0", true)]
        [InlineData("v1.0.0", "0.9.9", true)]
        [InlineData("v0.1.0", "0.1.0", false)]
        [InlineData("v0.1.0", "0.2.0", false)]
        [InlineData("v0.10.0", "0.9.0", true)]
        [InlineData("v0.2.0-beta", "0.1.0", true)]
        [InlineData("latest", "0.1.0", false)]
        [InlineData("v0.2.0", "garbage", false)]
        public void NewerVersionIsDetected(string Latest, string Current, bool Expected)
        {

            Assert.Equal(Expected, UpdateChecker.GetIsNewer(Latest, Current));

        }// Numbers are compared as numbers (0.10 is after 0.9), and bad text never counts as newer.

        [Fact]
        public async Task NewerReleaseTurnsTheDotOn()
        {

            UpdateChecker Checker=GetChecker(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, "{\"tag_name\":\"v0.2.0\",\"name\":\"x\"}"), "0.1.0", out FakeHttpHandler Handler);

            Assert.True(await Checker.GetIsUpdateAvailableAsync(CancelToken));
            Assert.Equal("/repos/Scipion2/TeamOfLegends/releases/latest", Handler.Requests[0].Uri.AbsolutePath);

        }// GitHub's latest release route.

        [Fact]
        public async Task SameVersionKeepsTheDotOff()
        {

            UpdateChecker Checker=GetChecker(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, "{\"tag_name\":\"v0.1.0\"}"), "0.1.0", out FakeHttpHandler Handler);

            Assert.False(await Checker.GetIsUpdateAvailableAsync(CancelToken));

        }// Up to date.

        [Fact]
        public async Task NoReleaseYetKeepsTheDotOff()
        {

            UpdateChecker Checker=GetChecker(Request=>FakeHttpHandler.GetJson(HttpStatusCode.NotFound, "{\"message\":\"Not Found\"}"), "0.1.0", out FakeHttpHandler Handler);

            Assert.False(await Checker.GetIsUpdateAvailableAsync(CancelToken));

        }// A 404 is normal before the first release.

        [Fact]
        public async Task GitHubDownKeepsTheDotOff()
        {

            UpdateChecker Checker=GetChecker(Request=>FakeHttpHandler.GetJson(HttpStatusCode.ServiceUnavailable, "down"), "0.1.0", out FakeHttpHandler Handler);

            Assert.False(await Checker.GetIsUpdateAvailableAsync(CancelToken));

        }// No crash at start-up because of the network.

        [Theory]
        [InlineData("not json")]
        [InlineData("[]")]
        [InlineData("{\"tag_name\":5}")]
        [InlineData("{}")]
        public async Task UnexpectedBodyKeepsTheDotOff(string Body)
        {

            UpdateChecker Checker=GetChecker(Request=>FakeHttpHandler.GetJson(HttpStatusCode.OK, Body), "0.1.0", out FakeHttpHandler Handler);

            Assert.False(await Checker.GetIsUpdateAvailableAsync(CancelToken));

        }// Anything odd means "unknown".

    }

}
