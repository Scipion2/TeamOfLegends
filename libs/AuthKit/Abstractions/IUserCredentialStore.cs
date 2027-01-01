// Contract of the storage of user credentials (the server provides a persistent version).
using System;
using System.Threading;
using System.Threading.Tasks;
using AuthKit.Model;

namespace AuthKit.Abstractions
{

    public interface IUserCredentialStore
    {

        // Returns the user with this normalized login, or null.
        Task<UserCredential?> GetByLoginAsync(string Login, CancellationToken CancelToken);

        // Stores a new user. Returns false, and stores nothing, when the login already exists.
        Task<bool> SetNewUserAsync(UserCredential User, CancellationToken CancelToken);

        // Replaces the password hash of an existing user.
        Task SetPasswordHashAsync(string UserId, string PasswordHash, CancellationToken CancelToken);

    }

}
