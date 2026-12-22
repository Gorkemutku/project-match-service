using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProjectMatch.Service.Contracts;
using ProjectMatch.Service.Data;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ProjectMatch.Service.Messaging
{
    // Identity.Service "kullanıcı kaydoldu" deyince boş profil açar.
    public sealed class UserRegisteredConsumer : BackgroundService
    {
        private const string ExchangeName = "campusbite.identity.events";
        private const string RoutingKey = "identity.user-registered";
        private const string QueueName = "campusbite.projectmatch.user-registered";
        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<UserRegisteredConsumer> _logger;
        private IConnection? _connection;

        public UserRegisteredConsumer(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            ILogger<UserRegisteredConsumer> logger)
        {
            _scopeFactory = scopeFactory;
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
                    _logger.LogWarning("[PROFILE] RabbitMQ'ya bağlanılamadı, tekrar denenecek: {Error}", ex.Message);
                    if (_connection is not null) await _connection.DisposeAsync();
                    _connection = null;
                    await Task.Delay(RetryDelay, stoppingToken);
                }
            }
        }

        private async Task StartConsumingAsync(CancellationToken stoppingToken)
        {
            var factory = new ConnectionFactory
            {
                HostName = _configuration["RabbitMq:HostName"] ?? "localhost",
                Port = _configuration.GetValue("RabbitMq:Port", 5672),
                UserName = _configuration["RabbitMq:UserName"] ?? "guest",
                Password = _configuration["RabbitMq:Password"] ?? "guest"
            };

            _connection = await factory.CreateConnectionAsync(stoppingToken);
            var channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

            await channel.ExchangeDeclareAsync(ExchangeName, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: stoppingToken);
            await channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
            await channel.QueueBindAsync(QueueName, ExchangeName, RoutingKey, cancellationToken: stoppingToken);
            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (_, ea) =>
            {
                try
                {
                    var evt = JsonSerializer.Deserialize<UserRegisteredEvent>(ea.Body.Span);
                    if (evt is null || evt.UserId == Guid.Empty || string.IsNullOrWhiteSpace(evt.FullName))
                    {
                        throw new JsonException("UserId veya FullName eksik.");
                    }

                    await CreateProfileAsync(evt, stoppingToken);
                    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
                }
                catch (JsonException ex)
                {
                    // Bozuk mesaj tekrar denense de düzelmez; kuyruğu tıkamasın diye bırakılır.
                    _logger.LogError(ex, "[PROFILE] Mesaj okunamadı, atlanıyor.");
                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    // Veritabanı kapalı olabilir: mesajı kuyruğa geri koy, sonra yine dene.
                    _logger.LogWarning("[PROFILE] Profil açılamadı, tekrar denenecek: {Error}", ex.Message);
                    await Task.Delay(RetryDelay, stoppingToken);
                    await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: stoppingToken);
                }
            };

            await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        }

        private async Task CreateProfileAsync(UserRegisteredEvent evt, CancellationToken cancellationToken)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ProjectMatchDbContext>();

            // Aynı mesaj iki kez gelirse ikincisi hiçbir şey yapmaz; doldurulmuş profil de ezilmez.
            await context.Database.ExecuteSqlAsync($"""
                INSERT INTO "StudentProfiles" ("UserId", "FullName", "Department", "Skills", "About")
                VALUES ({evt.UserId}, {evt.FullName}, '', ARRAY[]::text[], '')
                ON CONFLICT ("UserId") DO NOTHING
                """, cancellationToken);
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_connection is { IsOpen: true }) await _connection.CloseAsync(cancellationToken);
            await base.StopAsync(cancellationToken);
        }
    }
}
