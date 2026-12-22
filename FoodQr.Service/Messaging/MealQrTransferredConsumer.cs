using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using FoodQr.Service.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FoodQr.Service.Messaging;

public sealed class MealQrTransferredConsumer : BackgroundService
{
    private const string ExchangeName = "campusbite.foodqr.events";
    private const string QueueName = "campusbite.foodqr.notifications";
    private const string RoutingKey = "foodqr.transferred";

    private readonly IConfiguration _configuration;
    private readonly ILogger<MealQrTransferredConsumer> _logger;
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _processedMessageIds = new();

    private IConnection? _connection;
    private IChannel? _channel;

    public MealQrTransferredConsumer(
        IConfiguration configuration,
        ILogger<MealQrTransferredConsumer> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // İlk bağlantı kurulana kadar dene. Sonraki kopmalarda RabbitMQ.Client kendisi yeniden bağlanır.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await StartConsumingAsync(stoppingToken);
                break;
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning("[CONSUMER] RabbitMQ'ya bağlanılamadı, tekrar denenecek: {Error}", ex.Message);
                if (_connection is not null) await _connection.DisposeAsync();
                _connection = null;
                _channel = null;
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task StartConsumingAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMq:HostName"] ?? "localhost",
            UserName = _configuration["RabbitMq:UserName"] ?? "guest",
            Password = _configuration["RabbitMq:Password"] ?? "guest"
        };

        _connection = await factory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await _channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
        await _channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await _channel.QueueBindAsync(QueueName, ExchangeName, RoutingKey, cancellationToken: stoppingToken);
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            var messageId = Guid.TryParse(ea.BasicProperties?.MessageId, out var parsed)
                ? parsed
                : Guid.NewGuid();

            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.Span);
                var evt = JsonSerializer.Deserialize<MealQrTransferredEvent>(json);

                if (evt is null)
                {
                    await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                    return;
                }

                if (_processedMessageIds.TryAdd(messageId, DateTimeOffset.UtcNow))
                {
                    _logger.LogInformation(
                        "[CONSUMER OK] OfferId={OfferId} Seller={SellerUserId} Buyer={BuyerUserId} Date={MealDate} Hall={DiningHall}",
                        evt.OfferId, evt.SellerUserId, evt.BuyerUserId, evt.MealDate, evt.DiningHall);
                }

                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[CONSUMER ERR] MessageId={MessageId}", messageId);
                await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
            }
        };

        await _channel.BasicConsumeAsync(QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true }) await _channel.CloseAsync(cancellationToken);
        if (_connection is { IsOpen: true }) await _connection.CloseAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}