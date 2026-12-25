using System.ComponentModel.DataAnnotations;
using LostFound.Service.Models;

namespace LostFound.Service.Contracts;

public sealed class CreateClaimRequest
{
    [Required, MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(254)]
    public string ContactEmail { get; set; } = string.Empty;
}

public sealed class UpdateClaimStatusRequest
{
    [Required]
    public ClaimStatus? Status { get; set; }
}

// İlan sahibinin gördüğü başvuru.
public sealed record IncomingClaimResponse(
    Guid Id,
    Guid ClaimantUserId,
    string ClaimantName,
    string Message,
    string? ContactEmail, // Onaylanmadan önce null
    ClaimStatus Status,
    DateTimeOffset CreatedAt);

// Başvuranın gördüğü kendi başvurusu.
public sealed record MyClaimResponse(
    Guid Id,
    Guid ItemId,
    ItemType ItemType,
    string ItemTitle,
    ItemStatus ItemStatus,
    string OwnerName,
    string? OwnerContactEmail, // Onaylanmadan önce null
    string Message,
    ClaimStatus Status,
    DateTimeOffset CreatedAt);
