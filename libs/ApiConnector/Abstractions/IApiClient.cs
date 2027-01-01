// Contract of a JSON over HTTP client: send a request, get the raw text or a deserialized value.
using System;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Model;

namespace ApiConnector.Abstractions
{

    public interface IApiClient
    {

        // Sends the request and returns the response body as raw text (success statuses only, otherwise ApiException).
        Task<ApiRawResponse> GetRawAsync(ApiRequest Request, CancellationToken CancelToken);

        // Sends the request and deserializes the response body (success statuses only, otherwise ApiException).
        Task<ApiResponse<TResponse>> SendAsync<TResponse>(ApiRequest Request, CancellationToken CancelToken);

    }

}
