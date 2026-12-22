using Identity.Service.Data;
using Microsoft.EntityFrameworkCore;

namespace Identity.Service.Messaging;

// Giden kutusundaki mesajları sırayla RabbitMQ'ya taşıyan arka plan görevi.
public sealed class OutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    RabbitMqEventPublisher publisher,
    ILogger<OutboxDispatcher> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = PollInterval;

            try
            {
                await SendPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Mesaj tabloda durduğu için kaybolmaz; biraz sonra yeniden denenir.
                logger.LogWarning("[OUTBOX] Mesaj gönderilemedi, tekrar denenecek: {Error}", ex.Message);
                delay = RetryDelay;
            }

            await Task.Delay(delay, stoppingToken);
        }
    }

    private async Task SendPendingAsync(CancellationToken cancellationToken)
    {
        // DbContext istek başına üretilir; arka planda istek olmadığı için kapsamı biz açıyoruz.
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>();

        var pending = await dbContext.OutboxMessages
            .Where(m => m.SentAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        foreach (var message in pending)
        {
            await publisher.PublishUserRegisteredAsync(message.Id, message.Payload, cancellationToken);

            message.SentAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
