using System.Security.Cryptography;
using FoodQr.Service.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using FoodQr.Service.Messaging;
using Microsoft.IdentityModel.Tokens;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<FoodQrDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("FoodQrDb")));

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddSingleton<IFoodQrEventPublisher, RabbitMqFoodQrEventPublisher>();
builder.Services.AddHostedService<OutboxDispatcher>();
builder.Services.AddHostedService<MealQrTransferredConsumer>();
const string FrontendCorsPolicy = "CampusBiteFrontend";

builder.Services.AddCors(options =>
{
    options.AddPolicy(FrontendCorsPolicy, policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Identity.Service'in açık anahtarı: token doğrulamaya yeter, token üretmeye yetmez.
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
            RoleClaimType = "role", // [Authorize(Roles = ...)] token'daki bu alana bakar.
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new RsaSecurityKey(identityPublicKey),
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ClockSkew = TimeSpan.FromSeconds(30) // Sunucu saatleri arasındaki küçük fark payı.
        };
    });

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors(FrontendCorsPolicy);
app.UseAuthentication(); // Kimsin?
app.UseAuthorization();  // Buna iznin var mı?

app.MapControllers();

app.Run();
