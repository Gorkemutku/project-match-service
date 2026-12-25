namespace Identity.Service.Models;

// Kodu henüz girilmemiş kayıt. Hesap (AppUser) ancak doğru kod girilince oluşur.
public class PendingRegistration
{
    // Kaydı başlatan tarayıcıya verilir; kod yalnızca bu Id ile birlikte geçerlidir.
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string CodeHash { get; set; } = string.Empty; // Kodun kendisi hiçbir yerde tutulmaz.
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
