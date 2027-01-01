// Authenticator that adds nothing (public APIs).
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Abstractions;

namespace ApiConnector.Auth
{

    public sealed class NoAuthenticator : IApiAuthenticator
    {

        public Task SetAuthenticationAsync(HttpRequestMessage Request, CancellationToken CancelToken)
        {

            return Task.CompletedTask;

        }// Nothing to add.

    }

}
