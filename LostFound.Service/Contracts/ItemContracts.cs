using System.ComponentModel.DataAnnotations;
using LostFound.Service.Models;

namespace LostFound.Service.Contracts;

public sealed class CreateItemRequest
{
    // Nullable: alan hiç gönderilmezse sessizce Lost olmasın, 400 dönsün.
    [Required]
    public ItemType? Type { get; set; }

    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Location { get; set; } = string.Empty;

    [Required]
    public DateOnly? EventDate { get; set; }

    [MaxLength(300)]
    public string? Question { get; set; }

    [Required, EmailAddress, MaxLength(254)]
    public string ContactEmail { get; set; } = string.Empty;
}

public sealed class UpdateItemStatusRequest
{
    [Required]
    public ItemStatus? Status { get; set; }
}

public sealed record ItemResponse(
    Guid Id,
    Guid OwnerUserId,
    string OwnerName,
    ItemType Type,
    string Title,
    string Description,
    string Location,
    DateOnly EventDate,
    string? Question,
    string? ContactEmail, // Yalnızca ilan sahibine gider, diğerlerine null
    ItemStatus Status,
    bool AcceptsClaims,
    DateTimeOffset CreatedAt);
