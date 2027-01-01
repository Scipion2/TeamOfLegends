// Tests of the password policy.
using System;
using System.Collections.Generic;
using AuthKit.Passwords;
using Xunit;

namespace AuthKit.Tests
{

    public sealed class PasswordPolicyTests
    {

        [Theory]
        [InlineData("Abcdefghij12", true)]
        [InlineData("Correct-Horse-Battery-9", true)]
        [InlineData("Abcdefghi12", false)]
        [InlineData("abcdefghij12", false)]
        [InlineData("ABCDEFGHIJ12", false)]
        [InlineData("Abcdefghijkl", false)]
        [InlineData("", false)]
        public void AcceptsOnlyPasswordsThatFollowEveryRule(string Password, bool Expected)
        {

            Assert.Equal(Expected, PasswordPolicy.IsAcceptable(Password));

        }// 12 characters, one uppercase, one lowercase, one digit.

        [Fact]
        public void LengthLimitsAreInclusive()
        {

            string Filler=new string('a', PasswordPolicy.MaximumLength-2);

            Assert.True(PasswordPolicy.IsAcceptable("A1"+Filler));
            Assert.False(PasswordPolicy.IsAcceptable("A1"+Filler+"a"));

        }// Exactly 128 is accepted, 129 is not.

        [Fact]
        public void ViolationsListEveryBrokenRule()
        {

            IReadOnlyList<PasswordViolation> Violations=PasswordPolicy.GetViolations("abc");

            Assert.Contains(PasswordViolation.TooShort, Violations);
            Assert.Contains(PasswordViolation.MissingUppercase, Violations);
            Assert.Contains(PasswordViolation.MissingDigit, Violations);
            Assert.DoesNotContain(PasswordViolation.MissingLowercase, Violations);

        }// The caller can tell the user what to fix.

    }

}
