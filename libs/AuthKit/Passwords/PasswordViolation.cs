// A rule of the password policy that a password can break.
using System;

namespace AuthKit.Passwords
{

    public enum PasswordViolation
    {

        TooShort,
        TooLong,
        MissingUppercase,
        MissingLowercase,
        MissingDigit,

    }

}
