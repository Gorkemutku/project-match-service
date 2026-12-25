namespace Events.Service.Models;

public enum ManagerStatus
{
    Pending,
    Approved,
    Rejected // Reddedildi ya da yetkisi alındı
}

// "Bu kulübün başkanıyım" isteği. Approved ise kişi o kulüp adına etkinlik açabilir.
public class ClubManager
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClubId { get; set; }
    public Club? Club { get; set; }

    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty; // Yönetici kişiyi tanıyabilsin diye

    public ManagerStatus Status { get; set; } = ManagerStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }
}
