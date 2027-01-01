// Test network: answers each request with the next scripted response and records what was sent.
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ApiConnector.Tests.Support
{

    internal sealed class StubHandler : HttpMessageHandler
    {

        private readonly Queue<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>> Script=new Queue<Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>>();

        // Address and selected headers of every request received, in order.
        public List<Uri> Addresses { get; }=new List<Uri>();
        public List<string?> ApiKeyHeaders { get; }=new List<string?>();
        public List<string?> AuthorizationHeaders { get; }=new List<string?>();
        public List<string?> Bodies { get; }=new List<string?>();

        public void SetResponse(HttpStatusCode Status, string Body, int? RetryAfterSeconds=null)
        {

            Script.Enqueue((Request, Token)=>
            {

                HttpResponseMessage Response=new HttpResponseMessage(Status)
                {

                    Content=new StringContent(Body),

                };

                if(RetryAfterSeconds is not null)
                    Response.Headers.RetryAfter=new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(RetryAfterSeconds.Value));

                return Task.FromResult(Response);

            });

        }// Queues one response.

        public void SetHang()
        {

            Script.Enqueue(async (Request, Token)=>
            {

                await Task.Delay(Timeout.InfiniteTimeSpan, Token);

                return new HttpResponseMessage(HttpStatusCode.OK);

            });

        }// Queues a response that never comes (until cancelled).

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken CancelToken)
        {

            Addresses.Add(Request.RequestUri!);
            ApiKeyHeaders.Add(Request.Headers.TryGetValues("X-Api-Key", out IEnumerable<string>? Values) ? string.Join(",", Values) : null);
            AuthorizationHeaders.Add(Request.Headers.Authorization?.ToString());
            Bodies.Add(Request.Content is null ? null : await Request.Content.ReadAsStringAsync(CancelToken));

            if(Script.Count==0)
                throw new InvalidOperationException("No scripted response left.");

            return await Script.Dequeue()(Request, CancelToken);

        }// Records the request, then plays the next scripted step.

    }

}
