using System.ComponentModel.DataAnnotations;
using FoodQr.Service.Models;

namespace FoodQr.Service.Contracts;

public sealed record FoodQrRequestCreatedDto(
    Guid RequestId,
    Guid OfferId,
    Guid RequesterUserId,
    MealQrRequestStatus Status
);

public sealed record IncomingFoodQrRequestDto(
    Guid Id,
    string RequesterName,
    MealQrRequestStatus Status,
    DateTimeOffset CreatedAt
);

// Talep edenin gördüğü talep.
public sealed record MyFoodQrRequestDto(
    Guid Id,
    Guid OfferId,
    string SellerName,
    DateOnly MealDate,
    MealPeriod MealPeriod,
    string DiningHall,
    DateTimeOffset ExpiresAt,
    MealQrRequestStatus Status,
    MealQrOfferStatus OfferStatus,
    bool HasComplaint,
    bool CanComplain
);

public sealed class CreateComplaintRequest
{
    [Required, EnumDataType(typeof(ComplaintReason))]
    public ComplaintReason? Reason { get; set; }
}

public sealed record FoodQrTransferredDto(
    Guid OfferId,
    Guid RequestId,
    Guid SellerUserId,
    Guid BuyerUserId,
    DateOnly MealDate,
    MealQrOfferStatus OfferStatus
);

