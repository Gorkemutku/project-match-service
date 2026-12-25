using System.ComponentModel.DataAnnotations;
using Sharing.Service.Models;

namespace Sharing.Service.Contracts;

public sealed class CreateRequestRequest
{
    [Required, MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    [Required, EmailAddress, PersonalEmail, MaxLength(254)]
    public string ContactEmail { get; set; } = string.Empty;
}

public sealed class UpdateRequestStatusRequest
{
    [Required]
    public RequestStatus? Status { get; set; }
}

// İlan sahibinin gördüğü istek.
public sealed record IncomingRequestResponse(
    Guid Id,
    Guid RequesterUserId,
    string RequesterName,
    string Message,
    string? ContactEmail, // Seçilmeden önce null
    RequestStatus Status,
    DateTimeOffset CreatedAt);

// İsteği gönderenin gördüğü kendi isteği.
public sealed record MyRequestResponse(
    Guid Id,
    Guid ListingId,
    ListingType ListingType,
    string ListingTitle,
    ListingStatus ListingStatus,
    string OwnerName,
    string? OwnerContactEmail, // Seçilmeden önce null
    string Message,
    RequestStatus Status,
    DateTimeOffset CreatedAt);
