using System.Text.Json;
using Identity.Service.Contracts;
using Identity.Service.Data;
using Identity.Service.Models;
using Identity.Service.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Identity.Service.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    AppIdentityDbContext dbContext,
    IPasswordHasher<AppUser> passwordHasher,
    JwtTokenService tokenService,
    IConfiguration configuration) : ControllerBase
{
    // Kayıtlı olmayan e-postada da hash hesaplansın diye kullanılır (bkz. Login).
    private static readonly string DummyHash =
        new PasswordHasher<AppUser>().HashPassword(new AppUser(), Guid.NewGuid().ToString());

    private const int MaxFailedLogins = 5;
    private static readonly TimeSpan FailedLoginWindow = TimeSpan.FromMinutes(15);

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(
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

        var user = new AppUser { Email = email, FullName = request.FullName.Trim() };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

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

        return StatusCode(StatusCodes.Status201Created, ToResponse(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var email = SchoolEmail.Normalize(request.Email);
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is not null && !await TryCountAttemptAsync(user.Id, cancellationToken))
        {
            return TooManyAttempts(user);
        }

        // Hesap yoksa da aynı süreyi harca: yanıt hızından hangi e-postaların kayıtlı olduğu anlaşılmasın.
        var result = passwordHasher.VerifyHashedPassword(
            user ?? new AppUser(),
            user?.PasswordHash ?? DummyHash,
            request.Password);

        if (user is null || result == PasswordVerificationResult.Failed)
        {
            return Unauthorized("E-posta veya şifre hatalı.");
        }

        // Doğru şifre: sayaç sıfırlanır.
        await dbContext.Users
            .Where(u => u.Id == user.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.FailedLoginCount, 0)
                .SetProperty(u => u.FailedLoginsExpireAt, (DateTimeOffset?)null), cancellationToken);

        return Ok(ToResponse(user));
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        // Kimin şifresi değişecek? Yalnızca token'daki kişinin.
        var userId = Guid.Parse(User.FindFirst("sub")!.Value);
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (user is null)
        {
            return Unauthorized();
        }

        if (request.NewPassword == request.CurrentPassword)
        {
            return BadRequest("Yeni şifre mevcut şifreyle aynı olamaz.");
        }

        // Girişle aynı sayaç: açık kalmış bir oturumdan da sınırsız şifre denenemez.
        if (!await TryCountAttemptAsync(user.Id, cancellationToken))
        {
            return TooManyAttempts(user);
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (result == PasswordVerificationResult.Failed)
        {
            // 401 değil 400: oturum geçerli, yalnızca yazılan şifre yanlış.
            return BadRequest("Mevcut şifre hatalı.");
        }

        var newHash = passwordHasher.HashPassword(user, request.NewPassword);
        await dbContext.Users
            .Where(u => u.Id == user.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.PasswordHash, newHash)
                .SetProperty(u => u.FailedLoginCount, 0)
                .SetProperty(u => u.FailedLoginsExpireAt, (DateTimeOffset?)null), cancellationToken);

        return NoContent();
    }

    // Denemeyi şifreye bakmadan önce sayar; hak kalmadıysa false döner.
    // Kontrol ve artırma tek SQL UPDATE'inde olduğu için aynı anda gelen istekler sınırı aşamaz.
    private async Task<bool> TryCountAttemptAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now + FailedLoginWindow;

        var updated = await dbContext.Users
            .Where(u => u.Id == userId
                && (u.FailedLoginsExpireAt == null
                    || u.FailedLoginsExpireAt <= now
                    || u.FailedLoginCount < MaxFailedLogins))
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.FailedLoginCount, u =>
                    u.FailedLoginsExpireAt == null || u.FailedLoginsExpireAt <= now ? 1 : u.FailedLoginCount + 1)
                // Süre ilk denemede başlar, son hak kullanılınca yeniden 15 dakika olur.
                .SetProperty(u => u.FailedLoginsExpireAt, u =>
                    u.FailedLoginsExpireAt == null
                    || u.FailedLoginsExpireAt <= now
                    || u.FailedLoginCount + 1 >= MaxFailedLogins
                        ? expiresAt
                        : u.FailedLoginsExpireAt), cancellationToken);

        return updated == 1;
    }

    private ObjectResult TooManyAttempts(AppUser user)
    {
        var remaining = user.FailedLoginsExpireAt - DateTimeOffset.UtcNow ?? FailedLoginWindow;
        var minutes = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));
        return StatusCode(
            StatusCodes.Status429TooManyRequests,
            $"Çok fazla yanlış deneme yapıldı. {minutes} dakika sonra tekrar deneyin.");
    }

    private AuthResponse ToResponse(AppUser user)
    {
        var (token, expiresAt) = tokenService.Create(user);
        return new AuthResponse(token, expiresAt, user.Id, user.Email, user.FullName, tokenService.IsAdmin(user));
    }
}
