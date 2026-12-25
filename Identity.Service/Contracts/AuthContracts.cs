using System.ComponentModel.DataAnnotations;

namespace Identity.Service.Contracts;

public sealed class RegisterRequest
{
    [Required, MaxLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}

public sealed class VerifyRegistrationRequest
{
    public Guid RegistrationId { get; set; }

    [Required, RegularExpression("[0-9]{6}", ErrorMessage = "Kod 6 rakamdan oluşur.")]
    public string Code { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, MaxLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    [Required, MaxLength(128)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed record RegistrationStartedResponse(Guid RegistrationId, DateTimeOffset ExpiresAt);

public sealed record AuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    Guid UserId,
    string Email,
    string FullName,
    bool IsAdmin);
