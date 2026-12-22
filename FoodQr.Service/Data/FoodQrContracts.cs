using System.ComponentModel.DataAnnotations;
using FoodQr.Service.Models;

namespace FoodQr.Service.Contracts;

public sealed class CreateFoodQrOfferRequest
{
    [Required]
    public Guid SellerUserId { get; set; }

    [Required]
    public DateOnly MealDate { get; set; }

    // Nullable: alan hiç gönderilmezse sessizce Lunch olmasın, 400 dönsün.
    [Required]
    public MealPeriod? MealPeriod { get; set; }

    [Required]
    public IFormFile QrImage { get; set; } = default!;
}

public sealed record FoodQrOfferListItemDto(
    Guid Id,
    Guid SellerUserId,
    DateOnly MealDate,
    MealPeriod MealPeriod,
    string DiningHall,
    DateTimeOffset ExpiresAt,
    MealQrOfferStatus Status,
    DateTimeOffset CreatedAt
);

public sealed record FoodQrOfferCreatedDto(
    Guid Id,
    Guid SellerUserId,
    DateOnly MealDate,
    MealPeriod MealPeriod,
    MealQrOfferStatus Status
);