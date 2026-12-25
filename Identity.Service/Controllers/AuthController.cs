using Identity.Service.Contracts;
using Identity.Service.Data;
using Identity.Service.Models;
using Identity.Service.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Identity.Service.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    AppIdentityDbContext dbContext,
    IPasswordHasher<AppUser> passwordHasher,
    JwtTokenService tokenService) : ControllerBase
{
    // Kayıtlı olmayan e-postada da hash hesaplansın diye kullanılır (bkz. Login).
    private static readonly string DummyHash =
        new PasswordHasher<AppUser>().HashPassword(new AppUser(), Guid.NewGuid().ToString());

    private const int MaxFailedLogins = 5;
    private static readonly TimeSpan FailedLoginWindow = TimeSpan.FromMinutes(15);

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

        return Ok(tokenService.CreateResponse(user));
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
}
