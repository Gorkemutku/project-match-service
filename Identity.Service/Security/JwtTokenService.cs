using System.Security.Cryptography;
using Identity.Service.Models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Service.Security;

public sealed class JwtTokenService
{
    private readonly SigningCredentials _credentials;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly TimeSpan _lifetime;

    public JwtTokenService(IConfiguration configuration)
    {
        var pem = configuration["Jwt:PrivateKeyPem"]
            ?? throw new InvalidOperationException(
                "Jwt:PrivateKeyPem bulunamadı. Geliştirmede user-secrets içine eklenmelidir.");

        var rsa = RSA.Create();
        rsa.ImportFromPem(pem);

        // RS256: gizli anahtar imzalar, açık anahtar yalnızca doğrular.
        _credentials = new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256);
        _issuer = configuration["Jwt:Issuer"]!;
        _audience = configuration["Jwt:Audience"]!;
        _lifetime = TimeSpan.FromMinutes(configuration.GetValue<int>("Jwt:LifetimeMinutes"));
    }

    public (string Token, DateTimeOffset ExpiresAt) Create(AppUser user)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.Add(_lifetime);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _issuer,
            Audience = _audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _credentials,
            Claims = new Dictionary<string, object>
            {
                [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
                [JwtRegisteredClaimNames.Email] = user.Email,
                [JwtRegisteredClaimNames.Name] = user.FullName
            }
        });

        return (token, expiresAt);
    }
}
