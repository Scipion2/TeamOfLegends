// Description of one request, independent of HTTP details.
using System;
using System.Collections.Generic;
using System.Net.Http;

namespace ApiConnector.Model
{

    public sealed record ApiRequest
    {

        // HTTP method (GET by default).
        public HttpMethod Method { get; init; }=HttpMethod.Get;

        // Path segments, escaped one by one when the URL is built.
        public required IReadOnlyList<string> Path { get; init; }

        // Query string parameters, or null.
        public IReadOnlyDictionary<string, string>? Query { get; init; }

        // Extra headers for this request only, or null.
        public IReadOnlyDictionary<string, string>? Headers { get; init; }

        // Object serialized as JSON in the body, or null.
        public object? Body { get; init; }

        // Key under which the rate limiter counts this request.
        public string RateLimitKey { get; init; }="default";

    }

}
