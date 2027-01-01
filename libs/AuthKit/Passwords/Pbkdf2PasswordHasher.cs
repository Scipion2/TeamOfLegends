// PBKDF2-HMAC-SHA256 password hasher (OWASP: at least 600,000 iterations). Format: pbkdf2-sha256$iterations$salt$hash (salt and hash in base64).
using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AuthKit.Abstractions;

namespace AuthKit.Passwords
{

    public sealed class Pbkdf2PasswordHasher : IPasswordHasher
    {

        public const int DefaultIterations=600000;

        private const string FormatName="pbkdf2-sha256";
        private const int SaltSize=16;
        private const int HashSize=32;
        private const int MinimumIterations=1000;
        private const int MaximumIterations=10000000;

        private readonly int Iterations;

        // Lower costs exist for tests only: never use less than the default in production.
        public Pbkdf2PasswordHasher(int Iterations=DefaultIterations)
        {

            if(Iterations<MinimumIterations || Iterations>MaximumIterations)
                throw new ArgumentOutOfRangeException(nameof(Iterations), "The iteration count must be between "+MinimumIterations.ToString(CultureInfo.InvariantCulture)+" and "+MaximumIterations.ToString(CultureInfo.InvariantCulture)+".");

            this.Iterations=Iterations;

        }// Stores the cost.

        public string GetHash(string Password)
        {

            byte[] Salt=RandomNumberGenerator.GetBytes(SaltSize);
            byte[] Hash=Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(Password), Salt, Iterations, HashAlgorithmName.SHA256, HashSize);

            return string.Join("$", FormatName, Iterations.ToString(CultureInfo.InvariantCulture), Convert.ToBase64String(Salt), Convert.ToBase64String(Hash));

        }// Hashes with a new random salt.

        public bool IsPasswordValid(string Password, string StoredHash)
        {

            if(!TryParse(StoredHash, out int StoredIterations, out byte[] Salt, out byte[] ExpectedHash))
                return false;

            byte[] ActualHash=Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(Password), Salt, StoredIterations, HashAlgorithmName.SHA256, ExpectedHash.Length);

            // Constant time: the comparison duration does not reveal how many bytes matched.
            return CryptographicOperations.FixedTimeEquals(ActualHash, ExpectedHash);

        }// Recomputes the hash with the stored salt and cost, and compares in constant time.

        public bool IsRehashNeeded(string StoredHash)
        {

            if(!TryParse(StoredHash, out int StoredIterations, out byte[] Salt, out byte[] ExpectedHash))
                return true;

            return StoredIterations<Iterations;

        }// True for an unknown format or a lower cost.

        private static bool TryParse(string StoredHash, out int StoredIterations, out byte[] Salt, out byte[] Hash)
        {

            StoredIterations=0;
            Salt=Array.Empty<byte>();
            Hash=Array.Empty<byte>();

            string[] Parts=StoredHash.Split('$');

            if(Parts.Length!=4 || Parts[0]!=FormatName)
                return false;

            if(!int.TryParse(Parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out StoredIterations))
                return false;

            // A tampered cost could make one login very slow (or zero): refuse anything out of range.
            if(StoredIterations<MinimumIterations || StoredIterations>MaximumIterations)
                return false;

            try
            {

                Salt=Convert.FromBase64String(Parts[2]);
                Hash=Convert.FromBase64String(Parts[3]);

            }
            catch(FormatException)
            {

                return false;

            }

            return Salt.Length>=SaltSize && Hash.Length==HashSize;

        }// Splits and checks "pbkdf2-sha256$iterations$salt$hash"; false for anything malformed.

    }

}
