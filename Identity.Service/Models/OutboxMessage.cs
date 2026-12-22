namespace Identity.Service.Models;

// RabbitMQ'ya gönderilmeyi bekleyen mesaj ("giden kutusu").
public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid(); // Mesajın sabit kimliği; tekrar gönderilse de değişmez.
    public string Payload { get; set; } = string.Empty; // Event'in JSON hali
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? SentAt { get; set; } // null: henüz gönderilmedi
}
