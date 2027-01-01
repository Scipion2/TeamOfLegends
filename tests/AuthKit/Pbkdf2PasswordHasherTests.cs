// Tests of the PBKDF2 password hasher.
using System;
using AuthKit.Passwords;
using Xunit;

namespace AuthKit.Tests
{

    public sealed class Pbkdf2PasswordHasherTests
    {

        [Fact]
        public void CorrectPasswordIsAcceptedAndWrongOneRefused()
        {

            Pbkdf2PasswordHasher Hasher=new Pbkdf2PasswordHasher(1000);
            string Hash=Hasher.GetHash("Correct-Horse-Battery-9");

            Assert.True(Hasher.IsPasswordValid("Correct-Horse-Battery-9", Hash));
            Assert.False(Hasher.IsPasswordValid("Correct-Horse-Battery-8", Hash));
            Assert.False(Hasher.IsPasswordValid("", Hash));

        }// Exact match only.

        [Fact]
        public void UnicodePasswordsWork()
        {

            Pbkdf2PasswordHasher Hasher=new Pbkdf2PasswordHasher(1000);
            string Hash=Hasher.GetHash("Mot-de-passe-éèà-12");

            Assert.True(Hasher.IsPasswordValid("Mot-de-passe-éèà-12", Hash));

        }// Accents are hashed as UTF-8.

        [Fact]
        public void TheSamePasswordGivesDifferentHashes()
        {

            Pbkdf2PasswordHasher Hasher=new Pbkdf2PasswordHasher(1000);

            Assert.NotEqual(Hasher.GetHash("Correct-Horse-Battery-9"), Hasher.GetHash("Correct-Horse-Battery-9"));

        }// The salt is random.

        [Fact]
        public void DefaultCostIs600000AndTheFormatIsSelfDescribing()
        {

            Pbkdf2PasswordHasher Hasher=new Pbkdf2PasswordHasher();
            string Hash=Hasher.GetHash("Correct-Horse-Battery-9");
            string[] Parts=Hash.Split('$');

            Assert.Equal(4, Parts.Length);
            Assert.Equal("pbkdf2-sha256", Parts[0]);
            Assert.Equal("600000", Parts[1]);
            Assert.True(Hasher.IsPasswordValid("Correct-Horse-Battery-9", Hash));

        }// OWASP minimum for HMAC-SHA256.

        [Theory]
        [InlineData("")]
        [InlineData("plain text")]
        [InlineData("pbkdf2-sha256$abc$AAAA$AAAA")]
        [InlineData("pbkdf2-sha256$1000$!!!$!!!")]
        [InlineData("pbkdf2-sha256$0$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
        [InlineData("pbkdf2-sha256$99999999$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=")]
        [InlineData("md5$1000$AAAA$AAAA")]
        public void MalformedStoredHashIsRefusedWithoutThrowing(string StoredHash)
        {

            Pbkdf2PasswordHasher Hasher=new Pbkdf2PasswordHasher(1000);

            Assert.False(Hasher.IsPasswordValid("Correct-Horse-Battery-9", StoredHash));
            Assert.True(Hasher.IsRehashNeeded(StoredHash));

        }// A corrupted record must not crash the login, nor accept anything.

        [Fact]
        public void RehashIsNeededOnlyForALowerCost()
        {

            string OldHash=new Pbkdf2PasswordHasher(1000).GetHash("Correct-Horse-Battery-9");
            Pbkdf2PasswordHasher Current=new Pbkdf2PasswordHasher(2000);

            Assert.True(Current.IsRehashNeeded(OldHash));
            Assert.False(Current.IsRehashNeeded(Current.GetHash("Correct-Horse-Battery-9")));
            Assert.False(new Pbkdf2PasswordHasher(1000).IsRehashNeeded(Current.GetHash("Correct-Horse-Battery-9")));

        }// A higher stored cost is kept.

        [Fact]
        public void InvalidCostIsRejectedByTheConstructor()
        {

            Assert.Throws<ArgumentOutOfRangeException>(()=>new Pbkdf2PasswordHasher(10));

        }// No silly cost.

    }

}
