// One refresh session. Only the SHA-256 hash of the refresh token is stored, never the token itself.
using System;

namespace AuthKit.Sessions
{

    public sealed record Session(string Id, string UserId, string RefreshHash, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, bool IsRevoked);

}
