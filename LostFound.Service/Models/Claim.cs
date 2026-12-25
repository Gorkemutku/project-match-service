namespace LostFound.Service.Models;

public enum ClaimStatus
{
    Pending,
    Accepted,
    Rejected
}

// "Bu benim" (buldum ilanına) ya da "Ben buldum" (kaybettim ilanına) başvurusu.
public class Claim
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ItemId { get; set; }
    public LostFoundItem? Item { get; set; }

    public Guid ClaimantUserId { get; set; }
    public string ClaimantName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty; // Sorunun cevabı ya da mesaj
    public string ContactEmail { get; set; } = string.Empty;
    public ClaimStatus Status { get; set; } = ClaimStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }
}
