// In-memory credential store, for tests and prototypes. The server provides a persistent version.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AuthKit.Abstractions;
using AuthKit.Model;

namespace AuthKit.Memory
{

    public sealed class MemoryUserCredentialStore : IUserCredentialStore
    {

        private readonly Dictionary<string, UserCredential> UsersByLogin=new Dictionary<string, UserCredential>(StringComparer.Ordinal);
        private readonly object StoreLock=new object();

        public Task<UserCredential?> GetByLoginAsync(string Login, CancellationToken CancelToken)
        {

            lock(StoreLock)
            {

                return Task.FromResult(UsersByLogin.TryGetValue(Login, out UserCredential? Found) ? Found : null);

            }

        }// Finds the user by login.

        public Task<bool> SetNewUserAsync(UserCredential User, CancellationToken CancelToken)
        {

            lock(StoreLock)
            {

                return Task.FromResult(UsersByLogin.TryAdd(User.Login, User));

            }

        }// Adds the user unless the login exists.

        public Task SetPasswordHashAsync(string UserId, string PasswordHash, CancellationToken CancelToken)
        {

            lock(StoreLock)
            {

                List<KeyValuePair<string, UserCredential>> Entries=new List<KeyValuePair<string, UserCredential>>(UsersByLogin);

                for(int Index=0; Index<Entries.Count; Index++)
                {

                    if(Entries[Index].Value.UserId==UserId)
                    {

                        UsersByLogin[Entries[Index].Key]=Entries[Index].Value with { PasswordHash=PasswordHash };

                        break;

                    }

                }

            }

            return Task.CompletedTask;

        }// Replaces the hash of the user.

    }

}
