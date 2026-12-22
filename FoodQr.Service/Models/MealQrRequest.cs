namespace FoodQr.Service.Models;

public class MealQrRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OfferId { get; set; }
    public MealQrOffer? Offer { get; set; }

    public Guid RequesterUserId { get; set; }
    public string RequesterName { get; set; } = string.Empty; // Talep anında token'dan kopyalanır.
    public MealQrRequestStatus Status { get; set; } = MealQrRequestStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}