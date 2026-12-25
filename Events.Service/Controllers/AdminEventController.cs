using Events.Service.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Events.Service.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/events")]
public sealed class AdminEventController(EventsDbContext dbContext) : ControllerBase
{
    // Uygunsuz etkinliği tamamen kaldırır. Kulüp yetkilisi silemez, yalnızca iptal eder.
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await dbContext.Events.Where(e => e.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted == 1 ? NoContent() : NotFound("Etkinlik bulunamadı.");
    }
}
