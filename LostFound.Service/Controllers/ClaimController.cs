using LostFound.Service.Contracts;
using LostFound.Service.Data;
using LostFound.Service.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LostFound.Service.Controllers;

[ApiController]
[Authorize]
[Route("api/lost-found")]
public sealed class ClaimController(LostFoundDbContext dbContext) : ControllerBase
{
    private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);
    private string CurrentUserName => User.FindFirst("name")!.Value;

    [HttpPost("{itemId:guid}/claims")]
    public async Task<IActionResult> Create(
        Guid itemId,
        CreateClaimRequest request,
        CancellationToken cancellationToken)
    {
        var item = await dbContext.Items
            .AsNoTracking()
            .Include(i => i.Claims.Where(c => c.Status == ClaimStatus.Accepted))
            .FirstOrDefaultAsync(i => i.Id == itemId, cancellationToken);

        if (item is null)
        {
            return NotFound("İlan bulunamadı.");
        }

        if (item.OwnerUserId == CurrentUserId)
        {
            return BadRequest("Kendi ilanınıza başvuramazsınız.");
        }

        if (!item.AcceptsClaims)
        {
            return Conflict("Bu ilan artık başvuru almıyor.");
        }

        var claim = new Claim
        {
            ItemId = itemId,
            ClaimantUserId = CurrentUserId,
            ClaimantName = CurrentUserName,
            Message = request.Message.Trim(),
            ContactEmail = request.ContactEmail.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };
        dbContext.Claims.Add(claim);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return Conflict("Bu ilana zaten başvurdunuz.");
        }

        return StatusCode(StatusCodes.Status201Created, new { claim.Id });
    }

    // Cevapları yalnızca ilan sahibi okuyabilir.
    [HttpGet("{itemId:guid}/claims")]
    public async Task<ActionResult<IReadOnlyList<IncomingClaimResponse>>> GetForItem(
        Guid itemId,
        CancellationToken cancellationToken)
    {
        var item = await dbContext.Items
            .AsNoTracking()
            .Include(i => i.Claims)
            .FirstOrDefaultAsync(i => i.Id == itemId, cancellationToken);

        if (item is null)
        {
            return NotFound("İlan bulunamadı.");
        }

        if (item.OwnerUserId != CurrentUserId)
        {
            return Forbid();
        }

        return Ok(item.Claims
            .OrderBy(c => c.CreatedAt)
            .Select(c => new IncomingClaimResponse(
                c.Id,
                c.ClaimantUserId,
                c.ClaimantName,
                c.Message,
                c.Status == ClaimStatus.Accepted ? c.ContactEmail : null,
                c.Status,
                c.CreatedAt))
            .ToList());
    }

    [HttpGet("claims/mine")]
    public async Task<ActionResult<IReadOnlyList<MyClaimResponse>>> GetMine(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var claims = await dbContext.Claims
            .AsNoTracking()
            .Where(c => c.ClaimantUserId == userId)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new MyClaimResponse(
                c.Id,
                c.ItemId,
                c.Item!.Type,
                c.Item.Title,
                c.Item.Status,
                c.Item.OwnerName,
                c.Status == ClaimStatus.Accepted ? c.Item.ContactEmail : null,
                c.Message,
                c.Status,
                c.CreatedAt))
            .ToListAsync(cancellationToken);

        return Ok(claims);
    }

    // İlan sahibinin kararı: Accepted, Rejected ya da kararı geri almak için Pending.
    [HttpPatch("claims/{claimId:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid claimId,
        UpdateClaimStatusRequest request,
        CancellationToken cancellationToken)
    {
        var claim = await dbContext.Claims
            .Include(c => c.Item)
            .FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken);

        if (claim is null)
        {
            return NotFound("Başvuru bulunamadı.");
        }

        if (claim.Item!.OwnerUserId != CurrentUserId)
        {
            return Forbid();
        }

        if (claim.Item.Status != ItemStatus.Open)
        {
            return Conflict("İlan kapalı. Kararı değiştirmek için önce ilanı yeniden açın.");
        }

        claim.Status = request.Status!.Value;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return Conflict("Başka bir başvuru zaten onaylı. Önce o onayı geri alın.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict("Başvuru az önce geri çekildi.");
        }

        return NoContent();
    }

    // Yalnızca bekleyen başvuru geri çekilir. Reddedilen silinebilseydi
    // aynı kişi tekrar başvurup yeni cevaplar deneyebilirdi.
    [HttpDelete("claims/{claimId:guid}")]
    public async Task<IActionResult> Withdraw(Guid claimId, CancellationToken cancellationToken)
    {
        var claim = await dbContext.Claims
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == claimId, cancellationToken);

        if (claim is null)
        {
            return NotFound("Başvuru bulunamadı.");
        }

        if (claim.ClaimantUserId != CurrentUserId)
        {
            return Forbid();
        }

        // Durum, silme anında veritabanında bir kez daha kontrol edilir.
        var deleted = await dbContext.Claims
            .Where(c => c.Id == claimId && c.Status == ClaimStatus.Pending)
            .ExecuteDeleteAsync(cancellationToken);

        return deleted == 1 ? NoContent() : Conflict("Yalnızca bekleyen başvuru geri çekilebilir.");
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
