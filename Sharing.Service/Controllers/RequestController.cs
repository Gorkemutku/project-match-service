using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Sharing.Service.Contracts;
using Sharing.Service.Data;
using Sharing.Service.Models;

namespace Sharing.Service.Controllers;

[ApiController]
[Authorize]
[Route("api/listings")]
public sealed class RequestController(SharingDbContext dbContext) : ControllerBase
{
    private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);
    private string CurrentUserName => User.FindFirst("name")!.Value;

    [HttpPost("{listingId:guid}/requests")]
    public async Task<IActionResult> Create(
        Guid listingId,
        CreateRequestRequest request,
        CancellationToken cancellationToken)
    {
        var listing = await dbContext.Listings
            .AsNoTracking()
            .Include(l => l.Requests.Where(r => r.Status == RequestStatus.Accepted))
            .FirstOrDefaultAsync(l => l.Id == listingId, cancellationToken);

        if (listing is null)
        {
            return NotFound("İlan bulunamadı.");
        }

        if (listing.OwnerUserId == CurrentUserId)
        {
            return BadRequest("Kendi ilanınıza istek gönderemezsiniz.");
        }

        if (!listing.AcceptsRequests)
        {
            return Conflict("Bu ilan artık istek almıyor.");
        }

        var listingRequest = new ListingRequest
        {
            ListingId = listingId,
            RequesterUserId = CurrentUserId,
            RequesterName = CurrentUserName,
            Message = request.Message.Trim(),
            ContactEmail = request.ContactEmail.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        dbContext.Requests.Add(listingRequest);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return Conflict("Bu ilana zaten istek gönderdiniz.");
        }

        return StatusCode(StatusCodes.Status201Created, new { listingRequest.Id });
    }

    // İstekleri yalnızca ilan sahibi okuyabilir.
    [HttpGet("{listingId:guid}/requests")]
    public async Task<ActionResult<IReadOnlyList<IncomingRequestResponse>>> GetForListing(
        Guid listingId,
        CancellationToken cancellationToken)
    {
        var listing = await dbContext.Listings
            .AsNoTracking()
            .Include(l => l.Requests)
            .FirstOrDefaultAsync(l => l.Id == listingId, cancellationToken);

        if (listing is null)
        {
            return NotFound("İlan bulunamadı.");
        }

        if (listing.OwnerUserId != CurrentUserId)
        {
            return Forbid();
        }

        return Ok(listing.Requests
            .OrderBy(r => r.CreatedAt)
            .Select(r => new IncomingRequestResponse(
                r.Id,
                r.RequesterUserId,
                r.RequesterName,
                r.Message,
                r.Status == RequestStatus.Accepted ? r.ContactEmail : null,
                r.Status,
                r.CreatedAt))
            .ToList());
    }

    [HttpGet("requests/mine")]
    public async Task<ActionResult<IReadOnlyList<MyRequestResponse>>> GetMine(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var requests = await dbContext.Requests
            .AsNoTracking()
            .Where(r => r.RequesterUserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new MyRequestResponse(
                r.Id,
                r.ListingId,
                r.Listing!.Type,
                r.Listing.Title,
                r.Listing.Status,
                r.Listing.OwnerName,
                r.Status == RequestStatus.Accepted ? r.Listing.ContactEmail : null,
                r.Message,
                r.Status,
                r.CreatedAt))
            .ToListAsync(cancellationToken);

        return Ok(requests);
    }

    // İlan sahibinin kararı: Accepted (seç), Rejected ya da kararı geri almak için Pending.
    [HttpPatch("requests/{requestId:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid requestId,
        UpdateRequestStatusRequest request,
        CancellationToken cancellationToken)
    {
        var listingRequest = await dbContext.Requests
            .Include(r => r.Listing)
            .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);

        if (listingRequest is null)
        {
            return NotFound("İstek bulunamadı.");
        }

        if (listingRequest.Listing!.OwnerUserId != CurrentUserId)
        {
            return Forbid();
        }

        if (listingRequest.Listing.Status != ListingStatus.Open)
        {
            return Conflict("İlan kapalı. Kararı değiştirmek için önce ilanı yeniden açın.");
        }

        listingRequest.Status = request.Status!.Value;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return Conflict("Zaten birini seçtiniz. Önce o seçimi geri alın.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("İstek az önce geri çekildi.");
        }

        return NoContent();
    }

    // Yalnızca bekleyen istek geri çekilir. Reddedilen silinebilseydi
    // aynı kişi ilan sahibine tekrar tekrar istek gönderebilirdi.
    [HttpDelete("requests/{requestId:guid}")]
    public async Task<IActionResult> Withdraw(Guid requestId, CancellationToken cancellationToken)
    {
        var listingRequest = await dbContext.Requests
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);

        if (listingRequest is null)
        {
            return NotFound("İstek bulunamadı.");
        }

        if (listingRequest.RequesterUserId != CurrentUserId)
        {
            return Forbid();
        }

        // Durum, silme anında veritabanında bir kez daha kontrol edilir.
        var deleted = await dbContext.Requests
            .Where(r => r.Id == requestId && r.Status == RequestStatus.Pending)
            .ExecuteDeleteAsync(cancellationToken);

        return deleted == 1 ? NoContent() : Conflict("Yalnızca bekleyen istek geri çekilebilir.");
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
