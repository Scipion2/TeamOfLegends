// Settings of the authentication service.
using System;

namespace AuthKit.Service
{

    public sealed record AuthServiceOptions
    {

        // Lifetime of a refresh token (renewed at each refresh).
        public TimeSpan RefreshLifetime { get; init; }=TimeSpan.FromDays(30);

        // Longest accepted login.
        public int MaximumLoginLength { get; init; }=64;

    }

}
