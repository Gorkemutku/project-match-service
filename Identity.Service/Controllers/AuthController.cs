using System.Text.Json;
using Identity.Service.Contracts;
using Identity.Service.Data;
using Identity.Service.Models;
using Identity.Service.Security;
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

        // Hesap yoksa da aynı süreyi harca: yanıt hızından hangi e-postaların kayıtlı olduğu anlaşılmasın.
        var result = passwordHasher.VerifyHashedPassword(
            user ?? new AppUser(),
            user?.PasswordHash ?? DummyHash,
            request.Password);

        if (user is null || result == PasswordVerificationResult.Failed)
        {
            return Unauthorized("E-posta veya şifre hatalı.");
        }

        return Ok(ToResponse(user));
    }

    private AuthResponse ToResponse(AppUser user)
    {
        var (token, expiresAt) = tokenService.Create(user);
        return new AuthResponse(token, expiresAt, user.Id, user.Email, user.FullName);
    }
}
