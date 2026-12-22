using System.Text;
using RabbitMQ.Client;

namespace Identity.Service.Messaging;

public sealed class RabbitMqEventPublisher(IConfiguration configuration)
{
    private const string ExchangeName = "campusbite.identity.events";
    private const string UserRegisteredRoutingKey = "identity.user-registered";

    // RabbitMQ mesajı aldığını onaylamadan dönmez; ulaşamazsa hata fırlatır.
    public async Task PublishUserRegisteredAsync(Guid messageId, string payload, CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:HostName"] ?? "localhost",
            Port = configuration.GetValue("RabbitMq:Port", 5672),
            UserName = configuration["RabbitMq:UserName"] ?? "guest",
            Password = configuration["RabbitMq:Password"] ?? "guest"
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            cancellationToken);

        await channel.ExchangeDeclareAsync(
            ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);

        var properties = new BasicProperties
        {
            Persistent = true,
            ContentType = "application/json",
            MessageId = messageId.ToString()
        };

        // mandatory: henüz hiçbir servis dinlemiyorsa mesaj sessizce silinmez, outbox'ta bekler.
        await channel.BasicPublishAsync(
            ExchangeName,
            UserRegisteredRoutingKey,
            mandatory: true,
            basicProperties: properties,
            body: Encoding.UTF8.GetBytes(payload),
            cancellationToken: cancellationToken);
    }
}
