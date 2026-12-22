using FoodQr.Service.Models;

namespace FoodQr.Service.Contracts;

public sealed record FoodQrRequestCreatedDto(
    Guid RequestId,
    Guid OfferId,
    Guid RequesterUserId,
    MealQrRequestStatus Status
);

public sealed record FoodQrTransferredDto(
    Guid OfferId,
    Guid RequestId,
    Guid SellerUserId,
    Guid BuyerUserId,
    DateOnly MealDate,
    MealQrOfferStatus OfferStatus
);

