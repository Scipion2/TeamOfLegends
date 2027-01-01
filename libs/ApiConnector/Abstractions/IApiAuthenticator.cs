// Contract of the component that adds credentials to an outgoing request.
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ApiConnector.Abstractions
{

    public interface IApiAuthenticator
    {

        // Adds a header or a token to the request. Called once per attempt, so a token can be refreshed between attempts.
        Task SetAuthenticationAsync(HttpRequestMessage Request, CancellationToken CancelToken);

    }

}
