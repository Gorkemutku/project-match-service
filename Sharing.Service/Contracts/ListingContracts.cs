using System.ComponentModel.DataAnnotations;
using Sharing.Service.Models;

namespace Sharing.Service.Contracts;

// Düzenlemede tür yok: "Veriyorum" ilanı sonradan "Arıyorum" olursa gelen istekler anlamsızlaşır.
public class UpdateListingRequest
{
    // Nullable: alan hiç gönderilmezse sessizce ilk değeri almasın, 400 dönsün.
    [Required]
    public ListingCategory? Category { get; set; }

    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(254)]
    public string ContactEmail { get; set; } = string.Empty;
}

public sealed class CreateListingRequest : UpdateListingRequest
{
    [Required]
    public ListingType? Type { get; set; }
}

public sealed class UpdateListingStatusRequest
{
    [Required]
    public ListingStatus? Status { get; set; }
}

public sealed record ListingResponse(
    Guid Id,
    Guid OwnerUserId,
    string OwnerName,
    ListingType Type,
    ListingCategory Category,
    string Title,
    string Description,
    string? ContactEmail, // Yalnızca ilan sahibine gider, diğerlerine null
    Guid? PhotoId, // Görselin kendisi: GET /api/listings/photos/{photoId}
    ListingStatus Status,
    bool AcceptsRequests,
    DateTimeOffset CreatedAt);
