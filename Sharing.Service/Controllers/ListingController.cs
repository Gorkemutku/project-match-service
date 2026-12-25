using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sharing.Service.Contracts;
using Sharing.Service.Data;
using Sharing.Service.Models;

namespace Sharing.Service.Controllers;

[ApiController]
[Authorize]
[Route("api/listings")]
public sealed class ListingController(SharingDbContext dbContext) : ControllerBase
{
    // İmzası doğrulanmış token'dan okunur; istemci bu değerleri değiştiremez.
    private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);
    private string CurrentUserName => User.FindFirst("name")!.Value;

    // Yalnızca seçilen istek yüklenir; ilanın istek alıp almadığını bilmeye bu yeter.
    private IQueryable<Listing> ListingsWithAcceptedRequest =>
        dbContext.Listings.Include(l => l.Requests.Where(r => r.Status == RequestStatus.Accepted));

    // Açık ilanlar, en yeni üstte. ?type=Offer&category=Book ile süzülür.
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ListingResponse>>> GetOpen(
        [FromQuery] ListingType? type,
        [FromQuery] ListingCategory? category,
        CancellationToken cancellationToken)
    {
        var query = ListingsWithAcceptedRequest.AsNoTracking().Where(l => l.Status == ListingStatus.Open);
        if (type != null)
        {
            query = query.Where(l => l.Type == type);
        }

        if (category != null)
        {
            query = query.Where(l => l.Category == category);
        }

        var listings = await query.OrderByDescending(l => l.CreatedAt).ToListAsync(cancellationToken);
        return Ok(listings.Select(ToResponse).ToList());
    }

    // Kendi ilanlarım; kapananlar da görünür.
    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<ListingResponse>>> GetMine(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var listings = await ListingsWithAcceptedRequest
            .AsNoTracking()
            .Where(l => l.OwnerUserId == userId)
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync(cancellationToken);

        return Ok(listings.Select(ToResponse).ToList());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ListingResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var listing = await ListingsWithAcceptedRequest.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        return listing is null ? NotFound("İlan bulunamadı.") : Ok(ToResponse(listing));
    }

    [HttpPost]
    public async Task<ActionResult<ListingResponse>> Create(
        CreateListingRequest request,
        CancellationToken cancellationToken)
    {
        var listing = new Listing
        {
            OwnerUserId = CurrentUserId,
            OwnerName = CurrentUserName,
            Type = request.Type!.Value,
            CreatedAt = DateTimeOffset.UtcNow
        };
        Apply(listing, request);

        dbContext.Listings.Add(listing);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = listing.Id }, ToResponse(listing));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ListingResponse>> Update(
        Guid id,
        UpdateListingRequest request,
        CancellationToken cancellationToken)
    {
        var (listing, problem) = await FindOwnedAsync(id, cancellationToken);
        if (listing is null)
        {
            return problem!;
        }

        if (listing.Status != ListingStatus.Open)
        {
            return Conflict("Kapalı ilan düzenlenemez. Önce ilanı yeniden açın.");
        }

        Apply(listing, request);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(listing));
    }

    // Eşya verilince kapatma ya da yanlış kapatılanı yeniden açma.
    [HttpPatch("{id:guid}/status")]
    public async Task<ActionResult<ListingResponse>> UpdateStatus(
        Guid id,
        UpdateListingStatusRequest request,
        CancellationToken cancellationToken)
    {
        var (listing, problem) = await FindOwnedAsync(id, cancellationToken);
        if (listing is null)
        {
            return problem!;
        }

        listing.Status = request.Status!.Value;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(listing));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var (listing, problem) = await FindOwnedAsync(id, cancellationToken);
        if (listing is null)
        {
            return problem!;
        }

        await dbContext.Listings.Where(l => l.Id == id).ExecuteDeleteAsync(cancellationToken);
        return NoContent();
    }

    // Uygunsuz ilanı yönetici kaldırır. Rol, token'dan okunur.
    [HttpDelete("/api/admin/listings/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Remove(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await dbContext.Listings.Where(l => l.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted == 1 ? NoContent() : NotFound("İlan bulunamadı.");
    }

    // Düzenleme, kapatma ve silmenin ortak kontrolü: ilan var mı, senin mi?
    private async Task<(Listing? Listing, ActionResult? Problem)> FindOwnedAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var listing = await ListingsWithAcceptedRequest.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (listing is null)
        {
            return (null, NotFound("İlan bulunamadı."));
        }

        return listing.OwnerUserId == CurrentUserId ? (listing, null) : (null, Forbid());
    }

    private static void Apply(Listing listing, UpdateListingRequest request)
    {
        listing.Category = request.Category!.Value;
        listing.Title = request.Title.Trim();
        listing.Description = request.Description.Trim();
        listing.ContactEmail = request.ContactEmail.Trim();
    }

    private ListingResponse ToResponse(Listing listing) => new(
        listing.Id,
        listing.OwnerUserId,
        listing.OwnerName,
        listing.Type,
        listing.Category,
        listing.Title,
        listing.Description,
        listing.OwnerUserId == CurrentUserId ? listing.ContactEmail : null,
        listing.PhotoId,
        listing.Status,
        listing.AcceptsRequests,
        listing.CreatedAt);
}
