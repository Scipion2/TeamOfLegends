// Contract of the password hasher.
using System;

namespace AuthKit.Abstractions
{

    public interface IPasswordHasher
    {

        // Returns a self-describing hash (algorithm, cost, salt and hash) of the password.
        string GetHash(string Password);

        // True when the password matches the stored hash. A malformed stored hash gives false, never an exception.
        bool IsPasswordValid(string Password, string StoredHash);

        // True when the stored hash uses an older format or a lower cost than the current one (rehash after a successful login).
        bool IsRehashNeeded(string StoredHash);

    }

}
