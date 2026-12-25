using Events.Service.Contracts;
using Events.Service.Data;
using Events.Service.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Events.Service.Controllers;

// Yönetici rolü token'dan okunur; kulüp yetkisi ise burada, tabloda verilir.
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/clubs")]
public sealed class AdminClubController(EventsDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminClubResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var clubs = await dbContext.Clubs
            .AsNoTracking()
            .Include(c => c.Managers)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        return Ok(clubs.Select(ToResponse).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<AdminClubResponse>> Create(SaveClubRequest request, CancellationToken cancellationToken)
    {
        var club = new Club { CreatedAt = DateTimeOffset.UtcNow };
        club.Rename(request.Name);
        dbContext.Clubs.Add(club);

        return await SaveAsync(club, StatusCodes.Status201Created, cancellationToken);
    }

    [HttpPut("{clubId:guid}")]
    public async Task<ActionResult<AdminClubResponse>> Rename(
        Guid clubId,
        SaveClubRequest request,
        CancellationToken cancellationToken)
    {
        var club = await dbContext.Clubs
            .Include(c => c.Managers)
            .FirstOrDefaultAsync(c => c.Id == clubId, cancellationToken);

        if (club is null)
        {
            return NotFound("Kulüp bulunamadı.");
        }

        club.Rename(request.Name);
        return await SaveAsync(club, StatusCodes.Status200OK, cancellationToken);
    }

    [HttpDelete("{clubId:guid}")]
    public async Task<IActionResult> Delete(Guid clubId, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await dbContext.Clubs.Where(c => c.Id == clubId).ExecuteDeleteAsync(cancellationToken);
            return deleted == 1 ? NoContent() : NotFound("Kulüp bulunamadı.");
        }
        catch (PostgresException ex) when (ex.SqlState is PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation)
        {
            return Conflict("Etkinliği olan kulüp silinemez.");
        }
    }

    // Onaylama, reddetme ve verilmiş yetkiyi alma.
    [HttpPatch("managers/{managerId:guid}/status")]
    public async Task<IActionResult> UpdateManagerStatus(
        Guid managerId,
        UpdateManagerStatusRequest request,
        CancellationToken cancellationToken)
    {
        var status = request.Status!.Value;
        var updated = await dbContext.ClubManagers
            .Where(m => m.Id == managerId)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, status), cancellationToken);

        return updated == 1 ? NoContent() : NotFound("İstek bulunamadı.");
    }

    private async Task<ActionResult<AdminClubResponse>> SaveAsync(
        Club club,
        int successStatus,
        CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Conflict("Bu isimde bir kulüp zaten var.");
        }

        return StatusCode(successStatus, ToResponse(club));
    }

    private static AdminClubResponse ToResponse(Club club) => new(
        club.Id,
        club.Name,
        club.Managers
            .OrderBy(m => m.CreatedAt)
            .Select(m => new ClubManagerResponse(m.Id, m.UserId, m.UserName, m.UserEmail, m.Status, m.CreatedAt))
            .ToList());
}
