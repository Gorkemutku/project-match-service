using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectMatch.Service.Contracts;
using ProjectMatch.Service.Data;
using ProjectMatch.Service.Models;


namespace ProjectMatch.Service.Controllers
{
    
    [ApiController]
    [Authorize]
    [Route("api/projects-posts")]
    public class ProjectPostController : ControllerBase
    {
        private readonly ProjectMatchDbContext _Context;
        public ProjectPostController(ProjectMatchDbContext context)
        {
            _Context = context;
        }

        // İmzası doğrulanmış token'dan okunur; istemci bu değerleri değiştiremez.
        private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);
        private string CurrentUserName => User.FindFirst("name")!.Value;

        [HttpPost]
        public async Task<ActionResult<ProjectPostResponse>> Create([FromBody] CreateProjectPostRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Title))
            {
                return BadRequest("Title alanı boş bırakılamaz.");
            }

            var error = ValidateRoles(request.Roles) ?? ValidateDeadline(request.ApplicationDeadline);
            if (error != null)
            {
                return BadRequest(error);
            }

            var post = new ProjectPost
            {
                Id = Guid.NewGuid(),
                OwnerUserId = CurrentUserId,
                OwnerName = CurrentUserName,
                ContactEmail = request.ContactEmail.Trim(),
                Title = request.Title.Trim(),
                CompetitionOrTopic = request.CompetitionOrTopic.Trim(),
                Description = request.Description.Trim(),
                ApplicationDeadline = request.ApplicationDeadline,
                Roles = request.Roles.Select((role, index) => new ProjectRole
                {
                    Title = role.Title.Trim(),
                    RequiredSkills = CleanSkills(role.RequiredSkills),
                    Capacity = role.Capacity,
                    SortOrder = index
                }).ToList(),
                Status = ProjectPostStatus.Open,
                CreatedAt = DateTime.UtcNow
            };

            _Context.ProjectPosts.Add(post);
            await _Context.SaveChangesAsync();

            var response = await MapToResponseAsync(post);
            return CreatedAtAction(nameof(GetById), new { id = post.Id }, response);
        }
        [HttpGet]
        public async Task<ActionResult<List<ProjectPostResponse>>> GetAll()
        {
            var Posts= await _Context.ProjectPosts
                .AsNoTracking()
                .Include(x => x.Roles)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();
            var accepted = await CountAcceptedByRoleAsync(Posts.Select(p => p.Id).ToList());
            var response = Posts.Select(p => MapToResponse(p, accepted)).ToList();
            return Ok(response);
        }
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ProjectPostResponse>> GetById(Guid id)
        {
            var post = await _Context.ProjectPosts
                .AsNoTracking()
                .Include(x => x.Roles)
                .FirstOrDefaultAsync(x => x.Id == id);
            if (post == null)
            {
                return NotFound();
            }
            return Ok(await MapToResponseAsync(post));
        }
        [HttpPatch("{id:guid}/status")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateProjectPostStatusRequest request)
        {
            var post = await _Context.ProjectPosts
                .Include(x => x.Roles)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
            {
                return NotFound();
            }

            if (post.OwnerUserId != CurrentUserId)
            {
                return Forbid();
            }

            post.Status = request.Status!.Value;
            await _Context.SaveChangesAsync();

            return Ok(await MapToResponseAsync(post));
        }
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var post = await _Context.ProjectPosts
                .Include(x => x.Roles)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
            {
                return NotFound();
            }

            if (post.OwnerUserId != CurrentUserId)
            {
                return Forbid();
            }

            _Context.ProjectPosts.Remove(post);
            await _Context.SaveChangesAsync();

            return NoContent();
        }
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProjectPostRequest request)
        {
            var post = await _Context.ProjectPosts
                .Include(x => x.Roles)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
            {
                return NotFound();
            }

            if (post.OwnerUserId != CurrentUserId)
            {
                return Forbid();
            }

            if (request.Title != null)
            {
                if (string.IsNullOrWhiteSpace(request.Title))
                {
                    return BadRequest("Title alanı boş bırakılamaz.");
                }

                post.Title = request.Title.Trim();
            }

            if (request.CompetitionOrTopic != null)
            {
                post.CompetitionOrTopic = request.CompetitionOrTopic.Trim();
            }

            if (request.Description != null)
            {
                post.Description = request.Description.Trim();
            }

            if (request.ContactEmail != null)
            {
                post.ContactEmail = request.ContactEmail.Trim();
            }

            if (request.RemoveApplicationDeadline)
            {
                post.ApplicationDeadline = null;
            }
            else if (request.ApplicationDeadline != null)
            {
                var deadlineError = ValidateDeadline(request.ApplicationDeadline);
                if (deadlineError != null)
                {
                    return BadRequest(deadlineError);
                }

                post.ApplicationDeadline = request.ApplicationDeadline;
            }

            await using var tx = await _Context.Database.BeginTransactionAsync();

            if (request.Roles != null)
            {
                // Rolleri kilitle: biz kontenjanı değiştirirken aynı anda yeni üye kabul edilemesin.
                await _Context.Database.ExecuteSqlAsync(
                    $"""SELECT 1 FROM "ProjectRoles" WHERE "ProjectPostId" = {id} ORDER BY "Id" FOR UPDATE""");

                var accepted = await CountAcceptedByRoleAsync([id]);
                foreach (var (roleId, count) in accepted)
                {
                    var sent = request.Roles.FirstOrDefault(r => r?.Id == roleId);
                    if (sent == null)
                    {
                        return Conflict("Kabul edilmiş üyesi olan rol silinemez.");
                    }

                    if (sent.Capacity < count)
                    {
                        return Conflict("Kontenjan, kabul edilmiş üye sayısının altına indirilemez.");
                    }
                }

                var rolesError = ValidateRoles(request.Roles) ?? ApplyRoles(post, request.Roles);
                if (rolesError != null)
                {
                    return BadRequest(rolesError);
                }
            }

            await _Context.SaveChangesAsync();
            await tx.CommitAsync();

            return Ok(await MapToResponseAsync(post));
        }
        // İlanın rollerini gelen listeyle eşitler. Sorun varsa hata mesajı döner.
        private static string? ApplyRoles(ProjectPost post, List<ProjectRoleRequest> requested)
        {
            var existing = post.Roles.ToDictionary(r => r.Id);
            var sentIds = requested.Where(r => r.Id != null).Select(r => r.Id!.Value).ToList();

            if (sentIds.Distinct().Count() != sentIds.Count || sentIds.Any(id => !existing.ContainsKey(id)))
            {
                return "Rol Id'si bu ilana ait değil veya iki kez gönderilmiş.";
            }

            post.Roles.RemoveAll(r => !sentIds.Contains(r.Id));

            for (var i = 0; i < requested.Count; i++)
            {
                var source = requested[i];
                ProjectRole role;

                if (source.Id != null)
                {
                    role = existing[source.Id.Value];
                }
                else
                {
                    role = new ProjectRole();
                    post.Roles.Add(role);
                }

                role.Title = source.Title.Trim();
                role.RequiredSkills = CleanSkills(source.RequiredSkills);
                role.Capacity = source.Capacity;
                role.SortOrder = i;
            }

            return null;
        }

        private static string? ValidateRoles(List<ProjectRoleRequest> roles) =>
            roles.Any(r => r is null || string.IsNullOrWhiteSpace(r.Title)) ? "Rol adı boş bırakılamaz." : null;

        private static string? ValidateDeadline(DateOnly? deadline) =>
            deadline < TurkeyClock.Today() ? "Son başvuru tarihi geçmişte olamaz." : null;

        private static List<string> CleanSkills(List<string> skills) =>
            skills
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .ToList();

        // Rol başına kabul edilen kişi sayısı. Hiç üyesi olmayan rol sözlükte yer almaz.
        private Task<Dictionary<Guid, int>> CountAcceptedByRoleAsync(List<Guid> postIds) =>
            _Context.ProjectApplications
                .Where(a => a.Status == ApplicationStatus.Accepted && postIds.Contains(a.Role!.ProjectPostId))
                .GroupBy(a => a.ProjectRoleId)
                .Select(g => new { RoleId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.RoleId, x => x.Count);

        private async Task<ProjectPostResponse> MapToResponseAsync(ProjectPost post) =>
            MapToResponse(post, await CountAcceptedByRoleAsync([post.Id]));

        private ProjectPostResponse MapToResponse(ProjectPost post, Dictionary<Guid, int> accepted) => new()
        {
            Id = post.Id,
            OwnerUserId = post.OwnerUserId,
            OwnerName = post.OwnerName,
            Title = post.Title,
            CompetitionOrTopic = post.CompetitionOrTopic,
            Description = post.Description,
            ContactEmail = post.OwnerUserId == CurrentUserId ? post.ContactEmail : null,
            ApplicationDeadline = post.ApplicationDeadline,
            AcceptsApplications = post.AcceptsApplications(TurkeyClock.Today()),
            Roles = post.Roles.OrderBy(r => r.SortOrder).Select(r => new ProjectRoleResponse
            {
                Id = r.Id,
                Title = r.Title,
                RequiredSkills = r.RequiredSkills,
                Capacity = r.Capacity,
                AcceptedCount = accepted.GetValueOrDefault(r.Id),
                AcceptsApplications = post.AcceptsApplications(TurkeyClock.Today())
                    && accepted.GetValueOrDefault(r.Id) < r.Capacity
            }).ToList(),
            Status = post.Status,
            CreatedAt = post.CreatedAt
        };
    }
}
