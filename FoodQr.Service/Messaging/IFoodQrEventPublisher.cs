using FoodQr.Service.Contracts;

namespace FoodQr.Service.Messaging;

public interface IFoodQrEventPublisher
{
    Task PublishMealQrTransferredAsync(
        MealQrTransferredEvent evt,
        CancellationToken cancellationToken = default);
}