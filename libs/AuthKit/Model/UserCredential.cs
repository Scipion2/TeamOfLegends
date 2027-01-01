// What the authentication needs to know about a user: identifier, normalized login and stored password hash.
using System;

namespace AuthKit.Model
{

    public sealed record UserCredential(string UserId, string Login, string PasswordHash);

}
