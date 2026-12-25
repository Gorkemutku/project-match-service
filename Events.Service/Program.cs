using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Events.Service.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// 1) Bu servisin kendi veritabanı.
builder.Services.AddDbContext<EventsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("EventsDb")));

// 2) Identity.Service'in açık anahtarı: token doğrulamaya yeter, token üretmeye yetmez.
var identityPublicKey = RSA.Create();
identityPublicKey.ImportFromPem(builder.Configuration["Jwt:PublicKeyPem"]
    ?? throw new InvalidOperationException("Jwt:PublicKeyPem bulunamadı."));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // "sub" alanının adı değiştirilmesin.
        options.TokenValidationParameters = new TokenValidationParameters
        {
            RoleClaimType = "role", // [Authorize(Roles = "Admin")] token'daki bu alana bakar.
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new RsaSecurityKey(identityPublicKey),
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// 3) Tarayıcıdan yalnızca bizim ekranımız istek atabilir.
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy
        .WithOrigins("http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()));

// Enum'lar JSON'da sayı değil yazı: "Pending", "Approved".
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

var app = builder.Build();

app.UseCors();
app.UseAuthentication(); // Kimsin?
app.UseAuthorization();  // Buna iznin var mı?
app.MapControllers();

app.Run();
