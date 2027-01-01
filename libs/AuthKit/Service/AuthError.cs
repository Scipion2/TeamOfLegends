// Reason why an authentication operation failed.
using System;

namespace AuthKit.Service
{

    public enum AuthError
    {

        // Unknown login or wrong password (deliberately indistinguishable).
        InvalidCredentials,

        // Too many failed attempts: wait before trying again.
        AccountLocked,

        // The new password breaks the password policy.
        WeakPassword,

        // Registration with a login that already exists.
        LoginAlreadyUsed,

        // The login is empty or too long.
        InvalidLogin,

        // Unknown, expired, revoked or reused refresh token.
        InvalidRefreshToken,

    }

}
