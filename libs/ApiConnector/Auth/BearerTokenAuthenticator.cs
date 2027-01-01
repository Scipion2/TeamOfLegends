// Authenticator that sends "Authorization: Bearer <token>", the token being provided by a function (for example the server JWT).
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Abstractions;

namespace ApiConnector.Auth
{

    public sealed class BearerTokenAuthenticator : IApiAuthenticator
    {

        private readonly Func<CancellationToken, Task<string?>> TokenProvider;

        // The provider returns null when there is no token (the request is then sent without Authorization).
        public BearerTokenAuthenticator(Func<CancellationToken, Task<string?>> TokenProvider)
        {

            this.TokenProvider=TokenProvider;

        }// Stores the token provider.

        public async Task SetAuthenticationAsync(HttpRequestMessage Request, CancellationToken CancelToken)
        {

            string? Token=await TokenProvider(CancelToken).ConfigureAwait(false);

            if(!string.IsNullOrEmpty(Token))
                Request.Headers.Authorization=new AuthenticationHeaderValue("Bearer", Token);

        }// Asks for the current token and sets the header.

        public override string ToString()
        {

            return "BearerTokenAuthenticator";

        }// Never shows a token.

    }

}
