// Creates opaque refresh tokens (32 random bytes, base64url) and computes the SHA-256 hash that is stored instead of the token.
using System;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace AuthKit.Tokens
{

    public static class RefreshTokenGenerator
    {

        private const int TokenSize=32;

        public static string GetNewToken()
        {

            return Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenSize));

        }// A new unguessable token.

        public static string GetHash(string Token)
        {

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Token)));

        }// Hash to store. A fast hash is enough here: the token is random, so there is nothing to guess.

    }

}
