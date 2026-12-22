using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace FoodQr.Service.Messaging;

public sealed class RabbitMqOptions
{
    public string HostName { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public string UserName { get; init; } = "guest";
    public string Password { get; init; } = "guest";
    public string ExchangeName { get; init; } = "campusbite.foodqr.events";
    public string RoutingKey { get; init; } = "foodqr.transferred";
}

public sealed class RabbitMqFoodQrEventPublisher(
    IOptions<RabbitMqOptions> options) : IFoodQrEventPublisher
{
    private readonly RabbitMqOptions _options = options.Value;

    public async Task PublishMealQrTransferredAsync(
        Guid messageId,
        string payload,
        CancellationToken cancellationToken = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(
            // BasicPublishAsync, RabbitMQ "aldım" diyene kadar beklesin.
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: _options.ExchangeName,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);

        var body = Encoding.UTF8.GetBytes(payload);
        var props = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = messageId.ToString()
        };

        await channel.BasicPublishAsync(
            exchange: _options.ExchangeName,
            routingKey: _options.RoutingKey,
            mandatory: true, // Mesajı alacak kuyruk yoksa sessizce silinmesin, hata versin.
            basicProperties: props,
            body: body,
            cancellationToken: cancellationToken);
    }
}