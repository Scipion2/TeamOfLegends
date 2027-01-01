// Authenticator that sends a fixed key in a fixed header (for example X-Riot-Token).
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Abstractions;

namespace ApiConnector.Auth
{

    public sealed class HeaderApiKeyAuthenticator : IApiAuthenticator
    {

        private readonly string HeaderName;
        private readonly string HeaderValue;

        public HeaderApiKeyAuthenticator(string HeaderName, string HeaderValue)
        {

            if(string.IsNullOrWhiteSpace(HeaderName))
                throw new ArgumentException("The header name is required.", nameof(HeaderName));

            if(string.IsNullOrEmpty(HeaderValue))
                throw new ArgumentException("The key is required.", nameof(HeaderValue));

            this.HeaderName=HeaderName;
            this.HeaderValue=HeaderValue;

        }// Stores the header; the value is never exposed by any message or ToString.

        public Task SetAuthenticationAsync(HttpRequestMessage Request, CancellationToken CancelToken)
        {

            Request.Headers.Remove(HeaderName);
            Request.Headers.TryAddWithoutValidation(HeaderName, HeaderValue);

            return Task.CompletedTask;

        }// Sets the header on the request.

        public override string ToString()
        {

            return "HeaderApiKeyAuthenticator("+HeaderName+")";

        }// Shows the header name only, never the key.

    }

}
