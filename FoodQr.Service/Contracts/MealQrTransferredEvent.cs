namespace FoodQr.Service.Contracts;

public sealed record MealQrTransferredEvent(
	Guid OfferId,
	Guid SellerUserId,
	Guid BuyerUserId,
	DateOnly MealDate,
	string DiningHall,
	DateTimeOffset TransferredAt
);