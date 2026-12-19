namespace FoodQr.Service.Models;

public class MealQrOffer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SellerUserId { get; set; }
    public Guid? BuyerUserId { get; set; }

    public DateOnly MealDate { get; set; }
    public string DiningHall { get; set; } = string.Empty;
    public string QrStorageKey { get; set; } = string.Empty;

    public MealQrOfferStatus Status { get; set; } = MealQrOfferStatus.Available;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<MealQrRequest> Requests { get; set; } = new();
}