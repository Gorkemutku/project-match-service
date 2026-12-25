namespace Sharing.Service.Models;

public enum RequestStatus
{
    Pending,
    Accepted, // Seçildi: iki taraf birbirinin e-postasını görür
    Rejected
}

// "İstiyorum" ("Veriyorum" ilanına) ya da "Bende var" ("Arıyorum" ilanına) isteği.
public class ListingRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ListingId { get; set; }
    public Listing? Listing { get; set; }

    public Guid RequesterUserId { get; set; }
    public string RequesterName { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }
}
