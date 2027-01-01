// One rate limit: at most MaxRequests requests in any window of the given duration.
using System;

namespace ApiConnector.RateLimit
{

    public sealed record RateLimitRule(int MaxRequests, TimeSpan Window);

}
