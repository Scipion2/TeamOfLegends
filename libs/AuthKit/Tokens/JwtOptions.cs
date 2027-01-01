// Settings of the access tokens. The signing key comes from the application (read from an environment variable, never from the code).
using System;

namespace AuthKit.Tokens
{

    public sealed record JwtOptions
    {

        // Minimum size of the signing key, in bytes (HS256 needs 256 bits).
        public const int MinimumKeySize=32;

        public required string Issuer { get; init; }

        public required string Audience { get; init; }

        // Secret key of at least 32 random bytes.
        public required byte[] SigningKey { get; init; }

        // Lifetime of an access token.
        public TimeSpan AccessLifetime { get; init; }=TimeSpan.FromMinutes(15);

        // Tolerated difference between the clocks of the issuer and the verifier.
        public TimeSpan ClockSkew { get; init; }=TimeSpan.FromSeconds(30);

        public override string ToString()
        {

            return "JwtOptions(Issuer="+Issuer+", Audience="+Audience+")";

        }// Hides the signing key.

    }

}
