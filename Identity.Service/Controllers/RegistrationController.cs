using System.Security.Cryptography;
using System.Text.Json;
using Identity.Service.Contracts;
using Identity.Service.Data;
using Identity.Service.Mail;
using Identity.Service.Models;
using Identity.Service.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Identity.Service.Controllers;

// Kayıt iki adımdır: "register" kodu mail atar, "verify" kodu kontrol edip hesabı açar.
[ApiController]
[Route("api/auth")]
public sealed class RegistrationController(
    AppIdentityDbContext dbContext,
    IPasswordHasher<AppUser> passwordHasher,
    JwtTokenService tokenService,
    EmailSender emailSender,
    IConfiguration configuration,
    ILogger<RegistrationController> logger) : ControllerBase
{
    private const int MaxAttempts = 5;
    private const int MaxCodesPerHour = 5;
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);

    [HttpPost("register")]
    public async Task<ActionResult<RegistrationStartedResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var email = SchoolEmail.Normalize(request.Email);
        var allowedDomain = configuration["Auth:AllowedEmailDomain"]!;

        if (!SchoolEmail.IsAllowed(email, allowedDomain))
        {
            return BadRequest($"Yalnızca @{allowedDomain} uzantılı e-posta ile kayıt olabilirsiniz.");
        }

        if (await dbContext.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            return Conflict("Bu e-posta ile zaten bir hesap var.");
        }

        var now = DateTimeOffset.UtcNow;
        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6"); // "004217" gibi, tahmin edilemez
        var hashOwner = new AppUser();
        var pending = new PendingRegistration
        {
            Email = email,
            FullName = request.FullName.Trim(),
            PasswordHash = passwordHasher.HashPassword(hashOwner, request.Password),
            CodeHash = passwordHasher.HashPassword(hashOwner, code),
            CreatedAt = now,
            ExpiresAt = now + CodeLifetime
        };

        if (!await TrySavePendingAsync(pending, cancellationToken))
        {
            return StatusCode(
                StatusCodes.Status429TooManyRequests,
                "Bu adrese çok fazla kod gönderildi. Bir saat sonra tekrar deneyin.");
        }

        try
        {
            // Mailde ad soyad bilerek yok: başkasının adresine istediği yazıyı göndermek isteyen, ad alanını kullanabilirdi.
            await emailSender.SendAsync(
                email,
                "CampusBite doğrulama kodun",
                $"""
                CampusBite kayıt kodun: {code}

                Kod {CodeLifetime.TotalMinutes:0} dakika geçerli. Kodu kimseyle paylaşma.
                Kayıt olmaya çalışan sen değilsen bu maili yok say, hesap açılmaz.
                """,
                cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(ex, "Doğrulama maili gönderilemedi.");
            await dbContext.PendingRegistrations.Where(p => p.Id == pending.Id).ExecuteDeleteAsync(cancellationToken);
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                "Doğrulama maili gönderilemedi. Biraz sonra tekrar deneyin.");
        }

        return Accepted(new RegistrationStartedResponse(pending.Id, pending.ExpiresAt));
    }

    [HttpPost("verify")]
    public async Task<ActionResult<AuthResponse>> Verify(
        VerifyRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        // Denemeyi koda bakmadan önce say. Kontrol ve artırma tek SQL UPDATE'inde olduğu için
        // aynı anda gelen istekler 5 hakkı aşamaz.
        var now = DateTimeOffset.UtcNow;
        var counted = await dbContext.PendingRegistrations
            .Where(p => p.Id == request.RegistrationId && p.ExpiresAt > now && p.Attempts < MaxAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Attempts, p => p.Attempts + 1), cancellationToken);

        var pending = counted == 0
            ? null
            : await dbContext.PendingRegistrations
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.RegistrationId, cancellationToken);

        if (pending is null)
        {
            return BadRequest("Bu kod artık geçerli değil. Yeni kod isteyin.");
        }

        var result = passwordHasher.VerifyHashedPassword(new AppUser(), pending.CodeHash, request.Code);
        if (result == PasswordVerificationResult.Failed)
        {
            return BadRequest("Kod hatalı. Mailinize en son gelen kodu yazın.");
        }

        var user = new AppUser
        {
            Email = pending.Email,
            FullName = pending.FullName,
            PasswordHash = pending.PasswordHash
        };
        dbContext.Users.Add(user);

        // Duyuru, kullanıcıyla aynı anda kaydedilir; RabbitMQ'ya OutboxDispatcher gönderir.
        dbContext.OutboxMessages.Add(new OutboxMessage
        {
            Payload = JsonSerializer.Serialize(new UserRegisteredEvent(user.Id, user.FullName, user.CreatedAt)),
            CreatedAt = user.CreatedAt
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("Bu e-posta ile zaten bir hesap var.");
        }

        await dbContext.PendingRegistrations.Where(p => p.Email == user.Email).ExecuteDeleteAsync(cancellationToken);
        return StatusCode(StatusCodes.Status201Created, tokenService.CreateResponse(user));
    }

    // Bir adrese saatte en fazla 5 kod gider; sınır aşıldıysa false döner.
    private async Task<bool> TrySavePendingAsync(PendingRegistration pending, CancellationToken cancellationToken)
    {
        var hourAgo = pending.CreatedAt.AddHours(-1);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // Aynı adrese aynı anda gelen istekler burada sıraya girer, yoksa hepsi "henüz 5 olmadı" görürdü.
        await dbContext.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtext({pending.Email}))", cancellationToken);

        var sentInLastHour = await dbContext.PendingRegistrations
            .CountAsync(p => p.Email == pending.Email && p.CreatedAt > hourAgo, cancellationToken);
        if (sentInLastHour >= MaxCodesPerHour)
        {
            return false;
        }

        dbContext.PendingRegistrations.Add(pending);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        // Yarım kalmış eski kayıtlar birikmesin.
        await dbContext.PendingRegistrations.Where(p => p.CreatedAt <= hourAgo).ExecuteDeleteAsync(cancellationToken);
        return true;
    }
}
