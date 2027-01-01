// Contract of the storage of refresh sessions (the server provides a persistent version).
using System;
using System.Threading;
using System.Threading.Tasks;
using AuthKit.Sessions;

namespace AuthKit.Abstractions
{

    public interface ISessionStore
    {

        // Stores a new session.
        Task SetSessionAsync(Session NewSession, CancellationToken CancelToken);

        // Returns the session of this refresh hash, revoked or not (a revoked one reveals a reused token), or null.
        Task<Session?> GetByRefreshHashAsync(string RefreshHash, CancellationToken CancelToken);

        // Marks one session as revoked.
        Task SetRevokedAsync(string SessionId, CancellationToken CancelToken);

        // Marks every session of the user as revoked.
        Task SetAllRevokedAsync(string UserId, CancellationToken CancelToken);

    }

}
