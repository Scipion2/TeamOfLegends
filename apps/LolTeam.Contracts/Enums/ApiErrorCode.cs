// Machine readable reason of an error returned by the server.
using System;

namespace LolTeam.Contracts.Enums
{

    public enum ApiErrorCode
    {

        InvalidCredentials,
        AccountLocked,
        WeakPassword,
        LoginAlreadyUsed,
        InvalidLogin,
        InvalidRefreshToken,
        Unauthorized,
        Forbidden,
        NotFound,
        ValidationFailed,

        // A team rule refused the operation (the message says which one).
        RuleViolation,
        RiotUnavailable,
        RateLimited,
        ServerError,

    }

}
