// JSON over HTTP client: waits for a rate limit slot, authenticates, sends, retries transient failures, deserializes.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ApiConnector.Abstractions;
using ApiConnector.Errors;
using ApiConnector.Model;

namespace ApiConnector.Http
{

    public sealed class ApiClient : IApiClient
    {

        private readonly HttpClient Http;
        private readonly ApiClientOptions Options;
        private readonly IApiAuthenticator Authenticator;
        private readonly IRateLimiter Limiter;
        private readonly Func<TimeSpan, CancellationToken, Task> DelayFunction;

        // The HttpClient belongs to the caller (it is shared and not disposed here). DelayFunction is injectable for tests.
        public ApiClient(
            HttpClient Http,
            ApiClientOptions Options,
            IApiAuthenticator Authenticator,
            IRateLimiter Limiter,
            Func<TimeSpan, CancellationToken, Task>? DelayFunction=null)
        {

            this.Http=Http;
            this.Options=Options;
            this.Authenticator=Authenticator;
            this.Limiter=Limiter;
            this.DelayFunction=DelayFunction??Task.Delay;

        }// Stores the collaborators.

        public async Task<ApiRawResponse> GetRawAsync(ApiRequest Request, CancellationToken CancelToken)
        {

            string RelativeUrl=UrlBuilder.GetUrl(Request.Path, Request.Query);
            Uri Address=new Uri(Options.BaseAddress.AbsoluteUri.TrimEnd('/')+"/"+RelativeUrl);
            string Description=Request.Method.Method+" "+UrlBuilder.GetUrl(Request.Path, null);

            for(int Attempt=0; ; Attempt++)
            {

                CancelToken.ThrowIfCancellationRequested();

                await Limiter.WaitForSlotAsync(Request.RateLimitKey, CancelToken).ConfigureAwait(false);

                HttpStatusCode? Status=null;
                string Body="";
                IReadOnlyDictionary<string, string> Headers=new Dictionary<string, string>();
                TimeSpan? RetryAfter=null;
                Exception? NetworkError=null;

                try
                {

                    using HttpRequestMessage Message=await GetMessageAsync(Request, Address, CancelToken).ConfigureAwait(false);
                    using CancellationTokenSource Timeout=CancellationTokenSource.CreateLinkedTokenSource(CancelToken);

                    Timeout.CancelAfter(Options.Timeout);

                    using HttpResponseMessage Response=await Http.SendAsync(Message, Timeout.Token).ConfigureAwait(false);

                    Body=await Response.Content.ReadAsStringAsync(Timeout.Token).ConfigureAwait(false);
                    Status=Response.StatusCode;
                    Headers=GetHeaders(Response);
                    RetryAfter=GetRetryAfter(Response);

                }
                catch(HttpRequestException Error)
                {

                    NetworkError=Error;

                }
                catch(OperationCanceledException Error) when(!CancelToken.IsCancellationRequested)
                {

                    // Not the caller: the attempt ran out of time.
                    NetworkError=Error;

                }

                bool IsSuccess=Status is not null && (int)Status.Value>=200 && (int)Status.Value<300;

                if(IsSuccess)
                    return new ApiRawResponse(Status!.Value, Headers, Body);

                bool IsTransient=Status is null || Options.RetryStatusCodes.Contains(Status.Value);

                if(Status==HttpStatusCode.TooManyRequests && RetryAfter is not null)
                    Limiter.SetRetryAfter(Request.RateLimitKey, RetryAfter.Value);

                bool RetryAfterTooLong=RetryAfter is not null && RetryAfter.Value>Options.MaxRetryAfter;

                if(!IsTransient || Attempt>=Options.MaxRetries || RetryAfterTooLong)
                    throw GetException(Description, Status, Body, RetryAfter, IsTransient, NetworkError);

                TimeSpan Delay=RetryAfter??GetBackoffDelay(Attempt);

                await DelayFunction(Delay, CancelToken).ConfigureAwait(false);

            }

        }// Sends the request, retrying transient failures; returns only for a success status.

        public async Task<ApiResponse<TResponse>> SendAsync<TResponse>(ApiRequest Request, CancellationToken CancelToken)
        {

            ApiRawResponse Raw=await GetRawAsync(Request, CancelToken).ConfigureAwait(false);

            if(string.IsNullOrWhiteSpace(Raw.Body))
                return new ApiResponse<TResponse>(Raw.StatusCode, default, Raw.Headers);

            try
            {

                TResponse? Value=JsonSerializer.Deserialize<TResponse>(Raw.Body, Options.JsonOptions);

                return new ApiResponse<TResponse>(Raw.StatusCode, Value, Raw.Headers);

            }
            catch(JsonException Error)
            {

                throw new ApiException("The response body is not valid JSON for "+typeof(TResponse).Name+".", Raw.StatusCode, Raw.Body, null, false, Error);

            }

        }// Gets the raw response, then deserializes its body.

        private async Task<HttpRequestMessage> GetMessageAsync(ApiRequest Request, Uri Address, CancellationToken CancelToken)
        {

            HttpRequestMessage Message=new HttpRequestMessage(Request.Method, Address);

            try
            {

                if(!string.IsNullOrEmpty(Options.UserAgent))
                    Message.Headers.TryAddWithoutValidation("User-Agent", Options.UserAgent);

                Message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                if(Request.Headers is not null)
                {

                    List<KeyValuePair<string, string>> ExtraHeaders=new List<KeyValuePair<string, string>>(Request.Headers);

                    for(int Index=0; Index<ExtraHeaders.Count; Index++)
                        Message.Headers.TryAddWithoutValidation(ExtraHeaders[Index].Key, ExtraHeaders[Index].Value);

                }

                if(Request.Body is not null)
                {

                    string Json=JsonSerializer.Serialize(Request.Body, Request.Body.GetType(), Options.JsonOptions);

                    Message.Content=new StringContent(Json, Encoding.UTF8, "application/json");

                }

                // Last, so that the authenticator has the final word on the credential headers.
                await Authenticator.SetAuthenticationAsync(Message, CancelToken).ConfigureAwait(false);

                return Message;

            }
            catch
            {

                Message.Dispose();

                throw;

            }

        }// Builds the HTTP message of one attempt (disposed by the caller).

        private static Dictionary<string, string> GetHeaders(HttpResponseMessage Response)
        {

            Dictionary<string, string> Headers=new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            List<KeyValuePair<string, IEnumerable<string>>> ResponseHeaders=new List<KeyValuePair<string, IEnumerable<string>>>(Response.Headers);
            List<KeyValuePair<string, IEnumerable<string>>> ContentHeaders=new List<KeyValuePair<string, IEnumerable<string>>>(Response.Content.Headers);

            for(int Index=0; Index<ResponseHeaders.Count; Index++)
                Headers[ResponseHeaders[Index].Key]=string.Join(",", ResponseHeaders[Index].Value);

            for(int Index=0; Index<ContentHeaders.Count; Index++)
                Headers[ContentHeaders[Index].Key]=string.Join(",", ContentHeaders[Index].Value);

            return Headers;

        }// Copies the response and content headers (values joined with commas).

        private static TimeSpan? GetRetryAfter(HttpResponseMessage Response)
        {

            RetryConditionHeaderValue? RetryAfter=Response.Headers.RetryAfter;

            if(RetryAfter is null)
                return null;

            if(RetryAfter.Delta is not null)
                return RetryAfter.Delta;

            if(RetryAfter.Date is not null)
            {

                TimeSpan Remaining=RetryAfter.Date.Value-DateTimeOffset.UtcNow;

                return Remaining>TimeSpan.Zero ? Remaining : TimeSpan.Zero;

            }

            return null;

        }// Reads Retry-After, given either as a number of seconds or as a date.

        private TimeSpan GetBackoffDelay(int Attempt)
        {

            double Ticks=Options.InitialRetryDelay.Ticks*Math.Pow(2.0, Attempt);

            return TimeSpan.FromTicks((long)Math.Min(Ticks, Options.MaxRetryDelay.Ticks));

        }// 1 s, 2 s, 4 s... capped (Attempt starts at 0 for the first retry).

        private static ApiException GetException(string Description, HttpStatusCode? Status, string Body, TimeSpan? RetryAfter, bool IsTransient, Exception? NetworkError)
        {

            // Only the method and the path appear in the message: never the query string or any header (they may hold a key).
            string Message=Status is null
                ? Description+" failed without any response ("+(NetworkError?.GetType().Name??"unknown error")+")."
                : Description+" failed with HTTP "+((int)Status.Value).ToString(CultureInfo.InvariantCulture)+" ("+Status.Value+").";

            return new ApiException(Message, Status, Status is null ? null : Body, RetryAfter, IsTransient, NetworkError);

        }// Builds the final exception of a failed request.

    }

}
