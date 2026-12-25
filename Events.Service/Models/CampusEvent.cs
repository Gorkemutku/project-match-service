namespace Events.Service.Models;

public enum EventStatus
{
    Active,
    Cancelled // Silinmez; gelecek olanlar iptal edildiğini görsün.
}

public class CampusEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ClubId { get; set; }
    public Club? Club { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public string? FormUrl { get; set; } // Kayıt formu (Google Forms gibi), isteğe bağlı

    public EventStatus Status { get; set; } = EventStatus.Active;

    // Etkinlik kulübündür; kimin açtığını yalnızca kulüp yetkilileri ve yönetici görür.
    public Guid CreatedByUserId { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}
