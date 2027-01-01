// An HTTP "network" in memory: answers with what the test decides and records what was sent.
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace LolTeam.Client.Tests.Support
{

    internal sealed class FakeHttpHandler : HttpMessageHandler
    {

        internal sealed record Sent(HttpMethod Method, Uri Uri, string Body, string? Authorization);

        private readonly Func<Sent, HttpResponseMessage> Respond;

        public FakeHttpHandler(Func<Sent, HttpResponseMessage> Respond)
        {

            this.Respond=Respond;

        }// What to answer to each request.

        public List<Sent> Requests { get; }=new List<Sent>();

        public static HttpResponseMessage GetJson(HttpStatusCode Status, string Body)
        {

            return new HttpResponseMessage(Status) { Content=new StringContent(Body, System.Text.Encoding.UTF8, "application/json") };

        }// An answer with a JSON body.

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage Request, CancellationToken CancelToken)
        {

            string Body=Request.Content is null ? string.Empty : await Request.Content.ReadAsStringAsync(CancelToken);
            Sent Record=new Sent(Request.Method, Request.RequestUri!, Body, Request.Headers.Authorization?.ToString());

            Requests.Add(Record);

            return Respond(Record);

        }// Records the request, then answers.

    }

}
