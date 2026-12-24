namespace Identity.Service.Models;

public class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty; // Her zaman küçük harfle saklanır.
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty; // Şifrenin kendisi hiçbir yerde tutulmaz.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Yanlış şifre sayacı. Süresi (FailedLoginsExpireAt) dolunca sayaç yok sayılır.
    public int FailedLoginCount { get; set; }
    public DateTimeOffset? FailedLoginsExpireAt { get; set; }
}
