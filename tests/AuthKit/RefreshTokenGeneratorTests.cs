// Tests of the refresh token generator.
using System;
using AuthKit.Tokens;
using Xunit;

namespace AuthKit.Tests
{

    public sealed class RefreshTokenGeneratorTests
    {

        [Fact]
        public void TokensAreLongUniqueAndUrlSafe()
        {

            string First=RefreshTokenGenerator.GetNewToken();
            string Second=RefreshTokenGenerator.GetNewToken();

            Assert.Equal(43, First.Length);
            Assert.NotEqual(First, Second);
            Assert.DoesNotContain('+', First);
            Assert.DoesNotContain('/', First);
            Assert.DoesNotContain('=', First);

        }// 32 bytes in base64url give 43 characters.

        [Fact]
        public void HashIsStableAndDiffersFromTheToken()
        {

            string Token=RefreshTokenGenerator.GetNewToken();

            Assert.Equal(RefreshTokenGenerator.GetHash(Token), RefreshTokenGenerator.GetHash(Token));
            Assert.NotEqual(Token, RefreshTokenGenerator.GetHash(Token));
            Assert.Equal(64, RefreshTokenGenerator.GetHash(Token).Length);

        }// SHA-256 in hexadecimal.

    }

}
