namespace FoodQr.Service.Messaging;

public interface IFoodQrEventPublisher
{
    // RabbitMQ mesajı aldığını onaylamadan dönmez; ulaşamazsa hata fırlatır.
    Task PublishMealQrTransferredAsync(
        Guid messageId,
        string payload,
        CancellationToken cancellationToken = default);
}
