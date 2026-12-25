using LostFound.Service.Contracts;
using LostFound.Service.Data;
using LostFound.Service.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LostFound.Service.Controllers;

[ApiController]
[Authorize]
[Route("api/lost-found")]
public sealed class ItemController(LostFoundDbContext dbContext) : ControllerBase
{
    // İmzası doğrulanmış token'dan okunur; istemci bu değerleri değiştiremez.
    private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);
    private string CurrentUserName => User.FindFirst("name")!.Value;

    // Yalnızca onaylı başvuru yüklenir; ilanın başvuru alıp almadığını bilmeye bu yeter.
    private IQueryable<LostFoundItem> ItemsWithAcceptedClaim =>
        dbContext.Items.Include(i => i.Claims.Where(c => c.Status == ClaimStatus.Accepted));

    // Açık ilanlar. ?type=Lost veya ?type=Found ile süzülür.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ItemResponse>>> GetOpen(
        [FromQuery] ItemType? type,
        CancellationToken cancellationToken)
    {
        var query = ItemsWithAcceptedClaim.AsNoTracking().Where(i => i.Status == ItemStatus.Open);
        if (type != null)
        {
            query = query.Where(i => i.Type == type);
        }

        var items = await query.OrderByDescending(i => i.CreatedAt).ToListAsync(cancellationToken);
        return Ok(items.Select(ToResponse).ToList());
    }

    // Kendi ilanlarım; kapananlar da görünür.
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<ItemResponse>>> GetMine(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var items = await ItemsWithAcceptedClaim
            .AsNoTracking()
            .Where(i => i.OwnerUserId == userId)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(items.Select(ToResponse).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ItemResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var item = await ItemsWithAcceptedClaim.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        return item is null ? NotFound("İlan bulunamadı.") : Ok(ToResponse(item));
    }

    [HttpPost]
    public async Task<ActionResult<ItemResponse>> Create(CreateItemRequest request, CancellationToken cancellationToken)
    {
        if (request.EventDate > TurkeyClock.Today())
        {
            return BadRequest("Tarih gelecekte olamaz.");
        }

        var isFound = request.Type == ItemType.Found;
        if (isFound && string.IsNullOrWhiteSpace(request.Question))
        {
            return BadRequest("Bulduğunuz eşya için, cevabını yalnızca sahibinin bileceği bir soru yazın.");
        }

        var item = new LostFoundItem
        {
            OwnerUserId = CurrentUserId,
            OwnerName = CurrentUserName,
            Type = request.Type!.Value,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Location = request.Location.Trim(),
            EventDate = request.EventDate!.Value,
            Question = isFound ? request.Question!.Trim() : null,
            ContactEmail = request.ContactEmail.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.Items.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = item.Id }, ToResponse(item));
    }

    // "Sahibine ulaştı" diye kapatma ya da yanlış kapatılanı yeniden açma.
    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<ItemResponse>> UpdateStatus(
        Guid id,
        UpdateItemStatusRequest request,
        CancellationToken cancellationToken)
    {
        var item = await ItemsWithAcceptedClaim.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (item is null)
        {
            return NotFound("İlan bulunamadı.");
        }

        if (item.OwnerUserId != CurrentUserId)
        {
            return Forbid();
        }

        item.Status = request.Status!.Value;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(item));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var item = await dbContext.Items.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);
        if (item is null)
        {
            return NotFound("İlan bulunamadı.");
        }

        if (item.OwnerUserId != CurrentUserId)
        {
            return Forbid();
        }

        dbContext.Items.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private ItemResponse ToResponse(LostFoundItem item) => new(
        item.Id,
        item.OwnerUserId,
        item.OwnerName,
        item.Type,
        item.Title,
        item.Description,
        item.Location,
        item.EventDate,
        item.Question,
        item.OwnerUserId == CurrentUserId ? item.ContactEmail : null,
        item.Status,
        item.AcceptsClaims,
        item.CreatedAt);
}
