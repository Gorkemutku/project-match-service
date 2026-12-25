using System.ComponentModel.DataAnnotations;
using Events.Service.Models;

namespace Events.Service.Contracts;

public sealed class SaveClubRequest
{
    [Required, StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;
}

public sealed class UpdateManagerStatusRequest
{
    [Required]
    public ManagerStatus? Status { get; set; }
}

// Öğrencinin gördüğü kulüp. MyStatus null ise bu kulüpte bir isteği yok.
public sealed record ClubResponse(Guid Id, string Name, ManagerStatus? MyStatus);

// Yöneticinin gördüğü kulüp: kim yetkili, kim onay bekliyor.
public sealed record AdminClubResponse(Guid Id, string Name, IReadOnlyList<ClubManagerResponse> Managers);

public sealed record ClubManagerResponse(
    Guid Id,
    Guid UserId,
    string UserName,
    string UserEmail,
    ManagerStatus Status,
    DateTimeOffset CreatedAt);
