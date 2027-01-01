// Contract of the access token service.
using System;
using System.Threading.Tasks;
using AuthKit.Tokens;

namespace AuthKit.Abstractions
{

    public interface ITokenService
    {

        // Creates a short-lived signed access token for the user.
        string GetAccessToken(string UserId);

        // Checks signature, algorithm, issuer, audience and lifetime; never throws for a bad token.
        Task<TokenValidation> GetValidationAsync(string AccessToken);

    }

}
