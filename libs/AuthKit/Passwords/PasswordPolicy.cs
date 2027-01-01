// Rules a new password must follow: 12 to 128 characters, with an uppercase letter, a lowercase letter and a digit.
using System;
using System.Collections.Generic;

namespace AuthKit.Passwords
{

    public static class PasswordPolicy
    {

        public const int MinimumLength=12;
        public const int MaximumLength=128;

        public static IReadOnlyList<PasswordViolation> GetViolations(string Password)
        {

            List<PasswordViolation> Violations=new List<PasswordViolation>();

            // The length is counted in UTF-16 units: an emoji counts for 2.
            if(Password.Length<MinimumLength)
                Violations.Add(PasswordViolation.TooShort);

            if(Password.Length>MaximumLength)
                Violations.Add(PasswordViolation.TooLong);

            bool HasUppercase=false;
            bool HasLowercase=false;
            bool HasDigit=false;

            for(int Index=0; Index<Password.Length; Index++)
            {

                char Character=Password[Index];

                if(char.IsUpper(Character))
                    HasUppercase=true;
                else if(char.IsLower(Character))
                    HasLowercase=true;
                else if(Character>='0' && Character<='9')
                    HasDigit=true;

            }

            if(!HasUppercase)
                Violations.Add(PasswordViolation.MissingUppercase);

            if(!HasLowercase)
                Violations.Add(PasswordViolation.MissingLowercase);

            if(!HasDigit)
                Violations.Add(PasswordViolation.MissingDigit);

            return Violations;

        }// Lists every rule the password breaks (empty when it is acceptable).

        public static bool IsAcceptable(string Password)
        {

            return GetViolations(Password).Count==0;

        }// True when the password breaks no rule.

    }

}
