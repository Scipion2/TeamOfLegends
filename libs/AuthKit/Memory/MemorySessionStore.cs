// In-memory session store, for tests and prototypes. The server provides a persistent version.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AuthKit.Abstractions;
using AuthKit.Sessions;

namespace AuthKit.Memory
{

    public sealed class MemorySessionStore : ISessionStore
    {

        private readonly Dictionary<string, Session> SessionsById=new Dictionary<string, Session>(StringComparer.Ordinal);
        private readonly object StoreLock=new object();

        public Task SetSessionAsync(Session NewSession, CancellationToken CancelToken)
        {

            lock(StoreLock)
            {

                SessionsById[NewSession.Id]=NewSession;

            }

            return Task.CompletedTask;

        }// Stores or replaces the session.

        public Task<Session?> GetByRefreshHashAsync(string RefreshHash, CancellationToken CancelToken)
        {

            lock(StoreLock)
            {

                List<Session> Candidates=new List<Session>(SessionsById.Values);

                for(int Index=0; Index<Candidates.Count; Index++)
                {

                    if(Candidates[Index].RefreshHash==RefreshHash)
                        return Task.FromResult<Session?>(Candidates[Index]);

                }

            }

            return Task.FromResult<Session?>(null);

        }// Finds the session, revoked or not.

        public Task SetRevokedAsync(string SessionId, CancellationToken CancelToken)
        {

            lock(StoreLock)
            {

                if(SessionsById.TryGetValue(SessionId, out Session? Found))
                    SessionsById[SessionId]=Found with { IsRevoked=true };

            }

            return Task.CompletedTask;

        }// Revokes one session.

        public Task SetAllRevokedAsync(string UserId, CancellationToken CancelToken)
        {

            lock(StoreLock)
            {

                List<string> Ids=new List<string>(SessionsById.Keys);

                for(int Index=0; Index<Ids.Count; Index++)
                {

                    if(SessionsById[Ids[Index]].UserId==UserId)
                        SessionsById[Ids[Index]]=SessionsById[Ids[Index]] with { IsRevoked=true };

                }

            }

            return Task.CompletedTask;

        }// Revokes every session of the user.

    }

}
