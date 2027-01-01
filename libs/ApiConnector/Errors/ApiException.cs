// Error raised when a request fails for good. Carries the status, a truncated body and whether a later retry could work.
using System;
using System.Net;

namespace ApiConnector.Errors
{

    public sealed class ApiException : Exception
    {

        // Longest body kept in the exception.
        public const int MaxBodyLength=2000;

        // HTTP status, or null when no response was received (network error, timeout).
        public HttpStatusCode? StatusCode { get; }

        // Response body, cut to MaxBodyLength characters, or null.
        public string? RawBody { get; }

        // Delay requested by the server (Retry-After), or null.
        public TimeSpan? RetryAfter { get; }

        // True when the failure is temporary and the caller may try again later.
        public bool IsTransient { get; }

        public ApiException(string Message, HttpStatusCode? StatusCode, string? RawBody, TimeSpan? RetryAfter, bool IsTransient, Exception? InnerException=null)
            : base(Message, InnerException)
        {

            this.StatusCode=StatusCode;
            this.RawBody=RawBody is not null && RawBody.Length>MaxBodyLength ? RawBody.Substring(0, MaxBodyLength) : RawBody;
            this.RetryAfter=RetryAfter;
            this.IsTransient=IsTransient;

        }// Builds the exception and truncates the body.

    }

}
