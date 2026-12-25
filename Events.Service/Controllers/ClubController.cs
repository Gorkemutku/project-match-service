using Events.Service.Contracts;
using Events.Service.Data;
using Events.Service.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Events.Service.Controllers;

// Her öğrencinin yapabildikleri: kulüpleri görmek ve başkanlık isteği göndermek.
[ApiController]
[Authorize]
[Route("api/clubs")]
public sealed class ClubController(EventsDbContext dbContext) : ControllerBase
{
    private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClubResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var clubs = await dbContext.Clubs
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new ClubResponse(
                c.Id,
                c.Name,
                c.Managers
                    .Where(m => m.UserId == userId)
                    .Select(m => (ManagerStatus?)m.Status)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return Ok(clubs);
    }

    // "Bu kulübün başkanıyım." Yetki vermez, yalnızca yöneticinin onayına düşer.
    [HttpPost("{clubId:guid}/managers")]
    public async Task<IActionResult> RequestManagement(Guid clubId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Clubs.AnyAsync(c => c.Id == clubId, cancellationToken))
        {
            return NotFound("Kulüp bulunamadı.");
        }

        dbContext.ClubManagers.Add(new ClubManager
        {
            ClubId = clubId,
            UserId = CurrentUserId,
            UserName = User.FindFirst("name")!.Value,
            UserEmail = User.FindFirst("email")!.Value,
            CreatedAt = DateTimeOffset.UtcNow
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("Bu kulüp için zaten bir isteğiniz var.");
        }

        return StatusCode(StatusCodes.Status201Created);
    }

    // Bekleyen isteği geri çeker ya da yetkiyi bırakır.
    [HttpDelete("{clubId:guid}/managers/me")]
    public async Task<IActionResult> Leave(Guid clubId, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var deleted = await dbContext.ClubManagers
            .Where(m => m.ClubId == clubId && m.UserId == userId && m.Status != ManagerStatus.Rejected)
            .ExecuteDeleteAsync(cancellationToken);

        return deleted == 1 ? NoContent() : NotFound("Geri çekilecek bir isteğiniz yok.");
    }
}
