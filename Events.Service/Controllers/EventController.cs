using Events.Service.Contracts;
using Events.Service.Data;
using Events.Service.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Events.Service.Controllers;

// Etkinlikleri giriş yapan herkes görür; yalnızca kulübün onaylı yetkilisi değiştirir.
[ApiController]
[Authorize]
[Route("api/events")]
public sealed class EventController(EventsDbContext dbContext) : ControllerBase
{
    private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);

    // Bitmemiş etkinlikler, en yakın olan üstte. ?clubId=... ile süzülür.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventResponse>>> GetUpcoming(
        [FromQuery] Guid? clubId,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var query = dbContext.Events.Where(e => e.EndsAt > now);
        if (clubId != null)
        {
            query = query.Where(e => e.ClubId == clubId);
        }

        return Ok(await ToResponses(query.OrderBy(e => e.StartsAt)).ToListAsync(cancellationToken));
    }

    // Paylaşılan link, etkinlik bittikten sonra da açılır.
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var response = await FindResponseAsync(id, cancellationToken);
        return response is null ? NotFound("Etkinlik bulunamadı.") : Ok(response);
    }

    [HttpPost("/api/clubs/{clubId:guid}/events")]
    public async Task<ActionResult<EventResponse>> Create(
        Guid clubId,
        SaveEventRequest request,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Clubs.AnyAsync(c => c.Id == clubId, cancellationToken))
        {
            return NotFound("Kulüp bulunamadı.");
        }

        if (!await IsManagerAsync(clubId, cancellationToken))
        {
            return Forbid();
        }

        var error = Validate(request, currentStart: null);
        if (error != null)
        {
            return BadRequest(error);
        }

        var campusEvent = new CampusEvent
        {
            ClubId = clubId,
            CreatedByUserId = CurrentUserId,
            CreatedByName = User.FindFirst("name")!.Value,
            CreatedAt = DateTimeOffset.UtcNow
        };
        Apply(campusEvent, request);
        dbContext.Events.Add(campusEvent);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = campusEvent.Id },
            await FindResponseAsync(campusEvent.Id, cancellationToken));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EventResponse>> Update(
        Guid id,
        SaveEventRequest request,
        CancellationToken cancellationToken)
    {
        var (campusEvent, problem) = await FindManagedAsync(id, cancellationToken);
        if (campusEvent is null)
        {
            return problem!;
        }

        if (campusEvent.Status == EventStatus.Cancelled)
        {
            return Conflict("İptal edilen etkinlik düzenlenemez.");
        }

        var error = Validate(request, campusEvent.StartsAt);
        if (error != null)
        {
            return BadRequest(error);
        }

        Apply(campusEvent, request);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(await FindResponseAsync(id, cancellationToken));
    }

    // İptal etme ya da yanlışlıkla iptal edileni geri açma.
    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<EventResponse>> UpdateStatus(
        Guid id,
        UpdateEventStatusRequest request,
        CancellationToken cancellationToken)
    {
        var (campusEvent, problem) = await FindManagedAsync(id, cancellationToken);
        if (campusEvent is null)
        {
            return problem!;
        }

        campusEvent.Status = request.Status!.Value;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(await FindResponseAsync(id, cancellationToken));
    }

    // Kulüp yetkisi token'da değil tabloda: yetki alındığı anda burası false döner.
    private Task<bool> IsManagerAsync(Guid clubId, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        return dbContext.ClubManagers.AnyAsync(
            m => m.ClubId == clubId && m.UserId == userId && m.Status == ManagerStatus.Approved,
            cancellationToken);
    }

    // Düzenleme ve iptalin ortak kontrolü: etkinlik var mı, yetkili mi, bitmiş mi?
    private async Task<(CampusEvent? Event, ActionResult? Problem)> FindManagedAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var campusEvent = await dbContext.Events.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (campusEvent is null)
        {
            return (null, NotFound("Etkinlik bulunamadı."));
        }

        if (!await IsManagerAsync(campusEvent.ClubId, cancellationToken))
        {
            return (null, Forbid());
        }

        return campusEvent.EndsAt <= DateTimeOffset.UtcNow
            ? (null, Conflict("Biten etkinlik değiştirilemez."))
            : (campusEvent, null);
    }

    // currentStart: düzenlenen etkinliğin kayıtlı başlangıcı. Değişmediyse geçmişte olabilir,
    // yoksa başlamış bir etkinliğin salonu bile düzeltilemezdi.
    private static string? Validate(SaveEventRequest request, DateTimeOffset? currentStart)
    {
        var now = DateTimeOffset.UtcNow;
        if (request.StartsAt != currentStart && request.StartsAt <= now)
        {
            return "Başlangıç saati geçmişte olamaz.";
        }

        if (request.EndsAt <= request.StartsAt)
        {
            return "Bitiş saati başlangıçtan sonra olmalı.";
        }

        if (request.EndsAt <= now)
        {
            return "Bitiş saati geçmişte olamaz.";
        }

        return string.IsNullOrWhiteSpace(request.FormUrl) || IsWebLink(request.FormUrl)
            ? null
            : "Form linki http:// veya https:// ile başlayan geçerli bir adres olmalı.";
    }

    // "javascript:..." gibi linkler tıklanınca kod çalıştırabilir; yalnızca web adresi kabul edilir.
    private static bool IsWebLink(string value) =>
        Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static void Apply(CampusEvent campusEvent, SaveEventRequest request)
    {
        campusEvent.Title = request.Title.Trim();
        campusEvent.Description = request.Description.Trim();
        campusEvent.Location = request.Location.Trim();
        campusEvent.StartsAt = request.StartsAt!.Value.ToUniversalTime(); // Veritabanında hep UTC
        campusEvent.EndsAt = request.EndsAt!.Value.ToUniversalTime();
        campusEvent.FormUrl = string.IsNullOrWhiteSpace(request.FormUrl) ? null : request.FormUrl.Trim();
    }

    private Task<EventResponse?> FindResponseAsync(Guid id, CancellationToken cancellationToken) =>
        ToResponses(dbContext.Events.Where(e => e.Id == id)).FirstOrDefaultAsync(cancellationToken);

    private IQueryable<EventResponse> ToResponses(IQueryable<CampusEvent> events)
    {
        var userId = CurrentUserId;
        var isAdmin = User.IsInRole("Admin");

        return events
            .Select(e => new
            {
                Event = e,
                ClubName = e.Club!.Name,
                CanManage = e.Club.Managers.Any(m => m.UserId == userId && m.Status == ManagerStatus.Approved)
            })
            .Select(x => new EventResponse(
                x.Event.Id,
                x.Event.ClubId,
                x.ClubName,
                x.Event.Title,
                x.Event.Description,
                x.Event.Location,
                x.Event.StartsAt,
                x.Event.EndsAt,
                x.Event.FormUrl,
                x.Event.Status,
                x.CanManage,
                x.CanManage || isAdmin ? x.Event.CreatedByName : null,
                x.Event.CreatedAt));
    }
}
