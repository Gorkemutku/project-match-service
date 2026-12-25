namespace LostFound.Service.Models;

public enum ItemType
{
    Lost, // Kaybettim
    Found // Buldum
}

public enum ItemStatus
{
    Open,
    Returned // Sahibine ulaştı
}

public class LostFoundItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerUserId { get; set; } // İlanı açan (eşyanın sahibi olmayabilir)
    public string OwnerName { get; set; } = string.Empty;

    public ItemType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateOnly EventDate { get; set; } // Kaybolduğu ya da bulunduğu gün

    // Yalnızca "buldum" ilanında: cevabını gerçek sahibinin bileceği soru.
    public string? Question { get; set; }

    public string ContactEmail { get; set; } = string.Empty;
    public ItemStatus Status { get; set; } = ItemStatus.Open;
    public DateTimeOffset CreatedAt { get; set; }

    public List<Claim> Claims { get; set; } = [];

    // Açık ve henüz kimse onaylanmamış. Claims yüklenmiş olmalı (en azından onaylılar).
    public bool AcceptsClaims =>
        Status == ItemStatus.Open && Claims.All(c => c.Status != ClaimStatus.Accepted);
}
