// Tests of the HTTP client with a simulated network.
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Abstractions;
using ApiConnector.Auth;
using ApiConnector.Errors;
using ApiConnector.Http;
using ApiConnector.Model;
using ApiConnector.RateLimit;
using ApiConnector.Tests.Support;
using Xunit;

namespace ApiConnector.Tests
{

    public sealed class ApiClientTests
    {

        private sealed record Sample(string Name, int Score);

        private sealed class RecordingLimiter : IRateLimiter
        {

            public List<TimeSpan> RetryAfters { get; }=new List<TimeSpan>();

            public Task WaitForSlotAsync(string Key, CancellationToken CancelToken)
            {

                return Task.CompletedTask;

            }// Never waits.

            public void SetRetryAfter(string Key, TimeSpan Delay)
            {

                RetryAfters.Add(Delay);

            }// Records the request.

        }// Limiter that only remembers the Retry-After it receives.

        private static ApiRequest GetRequest()
        {

            return new ApiRequest { Path=new List<string> { "things", "Jean Michel" } };

        }// A simple GET request.

        private static ApiClient GetClient(StubHandler Handler, List<TimeSpan> Delays, IApiAuthenticator? Authenticator=null, IRateLimiter? Limiter=null, int MaxRetries=3, TimeSpan? Timeout=null)
        {

            ApiClientOptions Options=new ApiClientOptions
            {

                BaseAddress=new Uri("https://api.example.test/v1/"),
                MaxRetries=MaxRetries,
                Timeout=Timeout??TimeSpan.FromSeconds(30),
                UserAgent="TestAgent/1.0",

            };

            return new ApiClient(new HttpClient(Handler), Options, Authenticator??new NoAuthenticator(), Limiter??new NoRateLimiter(), (Delay, Token)=>
            {

                Delays.Add(Delay);

                return Task.CompletedTask;

            });

        }// Builds a client whose waiting time is recorded instead of really waited.

        [Fact]
        public async Task SendDeserializesCamelCaseJsonAndEscapesThePath()
        {

            StubHandler Handler=new StubHandler();

            Handler.SetResponse(HttpStatusCode.OK, "{\"name\":\"Ahri\",\"score\":7,\"unknown\":1}");

            ApiResponse<Sample> Response=await GetClient(Handler, new List<TimeSpan>()).SendAsync<Sample>(GetRequest(), TestContext.Current.CancellationToken);

            Assert.Equal(new Sample("Ahri", 7), Response.Value);
            Assert.Equal("https://api.example.test/v1/things/Jean%20Michel", Handler.Addresses[0].AbsoluteUri);

        }// Unknown fields are ignored, the space is escaped.

        [Fact]
        public async Task TooManyRequestsWaitsForRetryAfterThenSucceeds()
        {

            StubHandler Handler=new StubHandler();
            RecordingLimiter Limiter=new RecordingLimiter();
            List<TimeSpan> Delays=new List<TimeSpan>();

            Handler.SetResponse(HttpStatusCode.TooManyRequests, "slow down", 2);
            Handler.SetResponse(HttpStatusCode.OK, "{}");

            ApiRawResponse Response=await GetClient(Handler, Delays, null, Limiter).GetRawAsync(GetRequest(), TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, Response.StatusCode);
            Assert.Equal(new List<TimeSpan> { TimeSpan.FromSeconds(2) }, Delays);
            Assert.Equal(new List<TimeSpan> { TimeSpan.FromSeconds(2) }, Limiter.RetryAfters);

        }// The limiter is told and the client waits the requested 2 seconds.

        [Fact]
        public async Task TransientErrorsAreRetriedWithExponentialDelay()
        {

            StubHandler Handler=new StubHandler();
            List<TimeSpan> Delays=new List<TimeSpan>();

            Handler.SetResponse(HttpStatusCode.ServiceUnavailable, "");
            Handler.SetResponse(HttpStatusCode.BadGateway, "");
            Handler.SetResponse(HttpStatusCode.OK, "{}");

            await GetClient(Handler, Delays).GetRawAsync(GetRequest(), TestContext.Current.CancellationToken);

            Assert.Equal(new List<TimeSpan> { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2) }, Delays);
            Assert.Equal(3, Handler.Addresses.Count);

        }// 1 s then 2 s, success on the third attempt.

        [Fact]
        public async Task RetriesAreExhaustedAndTheErrorIsTransient()
        {

            StubHandler Handler=new StubHandler();

            for(int Index=0; Index<3; Index++)
                Handler.SetResponse(HttpStatusCode.ServiceUnavailable, "down");

            ApiException Error=await Assert.ThrowsAsync<ApiException>(()=>GetClient(Handler, new List<TimeSpan>(), null, null, 2).GetRawAsync(GetRequest(), TestContext.Current.CancellationToken));

            Assert.Equal(HttpStatusCode.ServiceUnavailable, Error.StatusCode);
            Assert.True(Error.IsTransient);
            Assert.Equal(3, Handler.Addresses.Count);

        }// Two retries allowed: three attempts in total.

        [Fact]
        public async Task PermanentErrorFailsAtOnceAndTheBodyIsTruncated()
        {

            StubHandler Handler=new StubHandler();

            Handler.SetResponse(HttpStatusCode.NotFound, new string('x', 5000));

            ApiException Error=await Assert.ThrowsAsync<ApiException>(()=>GetClient(Handler, new List<TimeSpan>()).GetRawAsync(GetRequest(), TestContext.Current.CancellationToken));

            Assert.Equal(HttpStatusCode.NotFound, Error.StatusCode);
            Assert.False(Error.IsTransient);
            Assert.Equal(ApiException.MaxBodyLength, Error.RawBody!.Length);
            Assert.Single(Handler.Addresses);

        }// A 404 is not retried.

        [Fact]
        public async Task TooLongRetryAfterFailsInsteadOfWaiting()
        {

            StubHandler Handler=new StubHandler();
            List<TimeSpan> Delays=new List<TimeSpan>();

            Handler.SetResponse(HttpStatusCode.TooManyRequests, "", 3600);

            ApiException Error=await Assert.ThrowsAsync<ApiException>(()=>GetClient(Handler, Delays).GetRawAsync(GetRequest(), TestContext.Current.CancellationToken));

            Assert.Equal(TimeSpan.FromHours(1), Error.RetryAfter);
            Assert.Empty(Delays);

        }// One hour is not waited for.

        [Fact]
        public async Task ApiKeyIsSentButNeverAppearsInTheError()
        {

            StubHandler Handler=new StubHandler();

            Handler.SetResponse(HttpStatusCode.Unauthorized, "denied");

            HeaderApiKeyAuthenticator Authenticator=new HeaderApiKeyAuthenticator("X-Api-Key", "test-secret-value");

            ApiException Error=await Assert.ThrowsAsync<ApiException>(()=>GetClient(Handler, new List<TimeSpan>(), Authenticator).GetRawAsync(GetRequest(), TestContext.Current.CancellationToken));

            Assert.Equal("test-secret-value", Handler.ApiKeyHeaders[0]);
            Assert.DoesNotContain("test-secret-value", Error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain("test-secret-value", Error.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("test-secret-value", Authenticator.ToString(), StringComparison.Ordinal);

        }// The key travels in the header only.

        [Fact]
        public async Task BearerTokenIsSentWhenAvailable()
        {

            StubHandler Handler=new StubHandler();

            Handler.SetResponse(HttpStatusCode.OK, "{}");
            Handler.SetResponse(HttpStatusCode.OK, "{}");

            int Calls=0;
            BearerTokenAuthenticator Authenticator=new BearerTokenAuthenticator(Token=>Task.FromResult<string?>(Calls++==0 ? "abc" : null));
            ApiClient Client=GetClient(Handler, new List<TimeSpan>(), Authenticator);

            await Client.GetRawAsync(GetRequest(), TestContext.Current.CancellationToken);
            await Client.GetRawAsync(GetRequest(), TestContext.Current.CancellationToken);

            Assert.Equal("Bearer abc", Handler.AuthorizationHeaders[0]);
            Assert.Null(Handler.AuthorizationHeaders[1]);

        }// Without a token there is no Authorization header.

        [Fact]
        public async Task PostBodyIsSerializedAsJson()
        {

            StubHandler Handler=new StubHandler();

            Handler.SetResponse(HttpStatusCode.OK, "{}");

            ApiRequest Request=new ApiRequest
            {

                Method=HttpMethod.Post,
                Path=new List<string> { "things" },
                Body=new Sample("Ahri", 7),

            };

            await GetClient(Handler, new List<TimeSpan>()).GetRawAsync(Request, TestContext.Current.CancellationToken);

            Assert.Equal("{\"name\":\"Ahri\",\"score\":7}", Handler.Bodies[0]);

        }// camelCase property names.

        [Fact]
        public async Task TimeoutIsReportedAsATransientError()
        {

            StubHandler Handler=new StubHandler();

            Handler.SetHang();

            ApiException Error=await Assert.ThrowsAsync<ApiException>(()=>GetClient(Handler, new List<TimeSpan>(), null, null, 0, TimeSpan.FromMilliseconds(50)).GetRawAsync(GetRequest(), TestContext.Current.CancellationToken));

            Assert.Null(Error.StatusCode);
            Assert.True(Error.IsTransient);

        }// No response within the timeout.

        [Fact]
        public async Task CallerCancellationIsNotRetriedNorWrapped()
        {

            StubHandler Handler=new StubHandler();

            Handler.SetHang();

            using CancellationTokenSource Cancellation=CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);

            Task<ApiRawResponse> Pending=GetClient(Handler, new List<TimeSpan>()).GetRawAsync(GetRequest(), Cancellation.Token);

            await Cancellation.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Pending);

        }// Cancelling by the caller surfaces as a cancellation.

        [Fact]
        public async Task InvalidJsonIsReportedAsApiException()
        {

            StubHandler Handler=new StubHandler();

            Handler.SetResponse(HttpStatusCode.OK, "not json");

            ApiException Error=await Assert.ThrowsAsync<ApiException>(()=>GetClient(Handler, new List<TimeSpan>()).SendAsync<Sample>(GetRequest(), TestContext.Current.CancellationToken));

            Assert.False(Error.IsTransient);

        }// A bad body is not a reason to retry.

    }

}
