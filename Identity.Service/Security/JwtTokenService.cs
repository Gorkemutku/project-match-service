using System.Security.Cryptography;
using Identity.Service.Contracts;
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
    private readonly HashSet<string> _adminEmails;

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

        // Yönetici e-postaları user-secrets içinde (Auth:AdminEmails:0, :1 ...). Liste boşsa yönetici yoktur.
        _adminEmails = (configuration.GetSection("Auth:AdminEmails").Get<string[]>() ?? [])
            .Select(SchoolEmail.Normalize)
            .ToHashSet();
    }

    // Bu servise gelen token'ları doğrulama kuralları; imza, ürettiğimiz anahtarla kontrol edilir.
    public TokenValidationParameters ValidationParameters => new()
    {
        ValidIssuer = _issuer,
        ValidAudience = _audience,
        IssuerSigningKey = _credentials.Key,
        ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
        ClockSkew = TimeSpan.FromSeconds(30)
    };

    private bool IsAdmin(AppUser user) => _adminEmails.Contains(user.Email);

    // Giriş ve kayıt doğrulama aynı cevabı döner.
    public AuthResponse CreateResponse(AppUser user)
    {
        var (token, expiresAt) = Create(user);
        return new AuthResponse(token, expiresAt, user.Id, user.Email, user.FullName, IsAdmin(user));
    }

    private (string Token, DateTimeOffset ExpiresAt) Create(AppUser user)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.Add(_lifetime);

        var claims = new Dictionary<string, object>
        {
            [JwtRegisteredClaimNames.Sub] = user.Id.ToString(),
            [JwtRegisteredClaimNames.Email] = user.Email,
            [JwtRegisteredClaimNames.Name] = user.FullName
        };
        if (IsAdmin(user))
        {
            claims["role"] = "Admin"; // Diğer servisler [Authorize(Roles = "Admin")] ile buna bakar.
        }

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _issuer,
            Audience = _audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _credentials,
            Claims = claims
        });

        return (token, expiresAt);
    }
}
