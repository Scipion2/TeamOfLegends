// Settings of the HTTP client: address, timeout, retries and JSON options.
using System;
using System.Collections.Generic;
using System.Net;
using System.Text.Json;

namespace ApiConnector.Model
{

    public sealed record ApiClientOptions
    {

        // Root address; every request path is appended to it.
        public required Uri BaseAddress { get; init; }

        // Maximum duration of one attempt.
        public TimeSpan Timeout { get; init; }=TimeSpan.FromSeconds(30);

        // Number of new attempts after the first one, for transient failures.
        public int MaxRetries { get; init; }=3;

        // Statuses that deserve a new attempt.
        public IReadOnlySet<HttpStatusCode> RetryStatusCodes { get; init; }=new HashSet<HttpStatusCode>
        {

            HttpStatusCode.TooManyRequests,
            HttpStatusCode.InternalServerError,
            HttpStatusCode.BadGateway,
            HttpStatusCode.ServiceUnavailable,
            HttpStatusCode.GatewayTimeout,

        };

        // Delay before the first retry; it doubles at each following retry.
        public TimeSpan InitialRetryDelay { get; init; }=TimeSpan.FromSeconds(1);

        // Upper bound of the computed retry delay.
        public TimeSpan MaxRetryDelay { get; init; }=TimeSpan.FromSeconds(30);

        // A Retry-After longer than this is not waited for: the request fails at once.
        public TimeSpan MaxRetryAfter { get; init; }=TimeSpan.FromMinutes(3);

        // Value of the User-Agent header, or null to send none.
        public string? UserAgent { get; init; }

        // JSON options used for request bodies and responses (camelCase and case-insensitive by default).
        public JsonSerializerOptions JsonOptions { get; init; }=new JsonSerializerOptions(JsonSerializerDefaults.Web);

    }

}
