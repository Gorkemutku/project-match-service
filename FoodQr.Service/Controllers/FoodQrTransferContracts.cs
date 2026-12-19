using System.ComponentModel.DataAnnotations;
using FoodQr.Service.Models;

namespace FoodQr.Service.Contracts;

public sealed class CreateFoodQrRequestDto
{
    [Required]
    public Guid RequesterUserId { get; set; }
}

public sealed record FoodQrRequestCreatedDto(
    Guid RequestId,
    Guid OfferId,
    Guid RequesterUserId,
    MealQrRequestStatus Status
);

public sealed class ApproveFoodQrRequestDto
{
    [Required]
    public Guid SellerUserId { get; set; }
}

public sealed record FoodQrTransferredDto(
    Guid OfferId,
    Guid RequestId,
    Guid SellerUserId,
    Guid BuyerUserId,
    DateOnly MealDate,
    MealQrOfferStatus OfferStatus
);

