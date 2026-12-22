using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ProjectMatch.Service.Contracts;
using ProjectMatch.Service.Data;
using ProjectMatch.Service.Models;

namespace ProjectMatch.Service.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api")]
    public class ProjectApplicationController : ControllerBase
    {
        private const string ChangedMessage = "Başvuru az önce değişti. Listeyi yenileyip tekrar deneyin.";

        private readonly ProjectMatchDbContext _Context;
        public ProjectApplicationController(ProjectMatchDbContext context)
        {
            _Context = context;
        }

        private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);
        private string CurrentUserName => User.FindFirst("name")!.Value;

        [HttpPost("projects-posts/{postId:guid}/roles/{roleId:guid}/applications")]
        public async Task<IActionResult> Apply(Guid postId, Guid roleId, [FromBody] CreateApplicationRequest request)
        {
            var userId = CurrentUserId;

            var role = await _Context.ProjectRoles
                .AsNoTracking()
                .Include(r => r.ProjectPost)
                .FirstOrDefaultAsync(r => r.Id == roleId && r.ProjectPostId == postId);

            if (role?.ProjectPost == null)
            {
                return NotFound("Rol bulunamadı.");
            }

            if (role.ProjectPost.OwnerUserId == userId)
            {
                return BadRequest("Kendi ilanınıza başvuramazsınız.");
            }

            if (!role.ProjectPost.AcceptsApplications(TurkeyClock.Today()))
            {
                return Conflict("Bu ilan artık başvuru almıyor.");
            }

            if (await CountAcceptedAsync(roleId) >= role.Capacity)
            {
                return Conflict("Bu rolün kontenjanı doldu.");
            }

            var application = new ProjectApplication
            {
                ProjectRoleId = roleId,
                ApplicantUserId = userId,
                ApplicantName = CurrentUserName,
                Message = request.Message.Trim(),
                ContactEmail = request.ContactEmail.Trim()
            };
            _Context.ProjectApplications.Add(application);

            try
            {
                await _Context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return Conflict("Bu role zaten başvurdunuz.");
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                return NotFound("Rol az önce silindi.");
            }

            return StatusCode(StatusCodes.Status201Created, new { application.Id });
        }

        [HttpGet("projects-posts/{postId:guid}/applications")]
        public async Task<ActionResult<List<IncomingApplicationResponse>>> GetForPost(Guid postId)
        {
            var ownerId = await _Context.ProjectPosts
                .Where(p => p.Id == postId)
                .Select(p => (Guid?)p.OwnerUserId)
                .FirstOrDefaultAsync();

            if (ownerId == null)
            {
                return NotFound("İlan bulunamadı.");
            }

            if (ownerId != CurrentUserId)
            {
                return Forbid();
            }

            return await _Context.ProjectApplications
                .Where(a => a.Role!.ProjectPostId == postId)
                .OrderBy(a => a.Role!.SortOrder)
                .ThenBy(a => a.CreatedAt)
                .Select(a => new IncomingApplicationResponse
                {
                    Id = a.Id,
                    RoleId = a.ProjectRoleId,
                    RoleTitle = a.Role!.Title,
                    ApplicantUserId = a.ApplicantUserId,
                    ApplicantName = a.ApplicantName,
                    Message = a.Message,
                    ContactEmail = a.Status == ApplicationStatus.Accepted ? a.ContactEmail : null,
                    Status = a.Status,
                    CreatedAt = a.CreatedAt
                })
                .ToListAsync();
        }

        [HttpGet("project-applications/mine")]
        public async Task<ActionResult<List<MyApplicationResponse>>> GetMine()
        {
            var userId = CurrentUserId;

            return await _Context.ProjectApplications
                .Where(a => a.ApplicantUserId == userId)
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new MyApplicationResponse
                {
                    Id = a.Id,
                    PostId = a.Role!.ProjectPostId,
                    PostTitle = a.Role.ProjectPost!.Title,
                    RoleId = a.ProjectRoleId,
                    RoleTitle = a.Role.Title,
                    OwnerName = a.Role.ProjectPost.OwnerName,
                    OwnerContactEmail = a.Status == ApplicationStatus.Accepted ? a.Role.ProjectPost.ContactEmail : null,
                    Message = a.Message,
                    Status = a.Status,
                    CreatedAt = a.CreatedAt
                })
                .ToListAsync();
        }

        [HttpPost("project-applications/{id:guid}/accept")]
        public async Task<IActionResult> Accept(Guid id)
        {
            await using var tx = await _Context.Database.BeginTransactionAsync();

            var application = await FindWithPostAsync(id);
            if (application == null)
            {
                return NotFound("Başvuru bulunamadı.");
            }

            var role = application.Role!;
            if (role.ProjectPost!.OwnerUserId != CurrentUserId)
            {
                return Forbid();
            }

            if (application.Status != ApplicationStatus.Pending)
            {
                return Conflict("Yalnızca bekleyen başvuru kabul edilebilir.");
            }

            // Rol satırını kilitle: aynı role gelen ikinci kabul, bu transaction bitene kadar burada bekler.
            var capacity = await _Context.Database
                .SqlQuery<int>($"""SELECT "Capacity" AS "Value" FROM "ProjectRoles" WHERE "Id" = {role.Id} FOR UPDATE""")
                .ToListAsync();

            if (capacity.Count == 0)
            {
                return NotFound("Rol az önce silindi.");
            }

            if (await CountAcceptedAsync(role.Id) >= capacity[0])
            {
                return Conflict("Bu rolün kontenjanı doldu.");
            }

            application.Status = ApplicationStatus.Accepted;

            var result = await SaveOrConflictAsync();
            if (result is NoContentResult)
            {
                await tx.CommitAsync();
            }

            return result;
        }

        [HttpPost("project-applications/{id:guid}/reject")]
        public async Task<IActionResult> Reject(Guid id)
        {
            var application = await FindWithPostAsync(id);
            if (application == null)
            {
                return NotFound("Başvuru bulunamadı.");
            }

            if (application.Role!.ProjectPost!.OwnerUserId != CurrentUserId)
            {
                return Forbid();
            }

            if (application.Status != ApplicationStatus.Pending)
            {
                return Conflict("Yalnızca bekleyen başvuru reddedilebilir.");
            }

            application.Status = ApplicationStatus.Rejected;
            return await SaveOrConflictAsync();
        }

        [HttpDelete("project-applications/{id:guid}")]
        public async Task<IActionResult> Withdraw(Guid id)
        {
            var application = await _Context.ProjectApplications.FirstOrDefaultAsync(a => a.Id == id);
            if (application == null)
            {
                return NotFound("Başvuru bulunamadı.");
            }

            if (application.ApplicantUserId != CurrentUserId)
            {
                return Forbid();
            }

            if (application.Status != ApplicationStatus.Pending)
            {
                return Conflict("Yalnızca bekleyen başvuru geri çekilebilir.");
            }

            _Context.ProjectApplications.Remove(application);
            return await SaveOrConflictAsync();
        }

        private Task<ProjectApplication?> FindWithPostAsync(Guid id) =>
            _Context.ProjectApplications
                .Include(a => a.Role)
                .ThenInclude(r => r!.ProjectPost)
                .FirstOrDefaultAsync(a => a.Id == id);

        private Task<int> CountAcceptedAsync(Guid roleId) =>
            _Context.ProjectApplications
                .CountAsync(a => a.ProjectRoleId == roleId && a.Status == ApplicationStatus.Accepted);

        // Başvuruyu biz okuduktan sonra başkası değiştirdiyse üzerine yazmak yerine 409 döner.
        private async Task<IActionResult> SaveOrConflictAsync()
        {
            try
            {
                await _Context.SaveChangesAsync();
                return NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(ChangedMessage);
            }
        }
    }
}
