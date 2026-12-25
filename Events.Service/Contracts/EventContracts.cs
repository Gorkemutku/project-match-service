using System.ComponentModel.DataAnnotations;
using Events.Service.Models;

namespace Events.Service.Contracts;

// Açma ve düzenleme aynı alanları kullanır.
public sealed class SaveEventRequest
{
    [Required, StringLength(150, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(3000)]
    public string Description { get; set; } = string.Empty;

    [Required, MaxLength(150)]
    public string Location { get; set; } = string.Empty;

    [Required]
    public DateTimeOffset? StartsAt { get; set; }

    [Required]
    public DateTimeOffset? EndsAt { get; set; }

    [MaxLength(2000)]
    public string? FormUrl { get; set; }
}

public sealed class UpdateEventStatusRequest
{
    [Required]
    public EventStatus? Status { get; set; }
}

public sealed record EventResponse(
    Guid Id,
    Guid ClubId,
    string ClubName,
    string Title,
    string Description,
    string Location,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string? FormUrl,
    EventStatus Status,
    bool CanManage, // Ekran düzenle/iptal butonlarını buna göre gösterir
    string? CreatedByName, // Yalnızca kulüp yetkilisine ve yöneticiye gider
    DateTimeOffset CreatedAt);
