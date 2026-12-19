using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectMatch.Service.Contracts;
using ProjectMatch.Service.Data;
using ProjectMatch.Service.Models;


namespace ProjectMatch.Service.Controllers
{
    
    [ApiController]
    [Route("api/projects-posts")]
    public class ProjectPostController : ControllerBase
    {
        private readonly ProjectMatchDbContext _Context;
        public ProjectPostController(ProjectMatchDbContext context)
        {
            _Context = context;
        }
        [HttpPost]
        public async Task<ActionResult<ProjectPostResponse>> Create([FromBody] CreateProjectPostRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Title))
            {
                return BadRequest("Title alanı boş bırakılamaz.");
            }

            var post = new ProjectPost
            {
                Id = Guid.NewGuid(),
                OwnerUserId = request.OwnerUserId,
                Title = request.Title.Trim(),
                CompetitionOrTopic = request.CompetitionOrTopic.Trim(),
                Description = request.Description.Trim(),
                RequiredSkills = request.RequiredSkills,
                Status = "OPEN",
                CreatedAt = DateTime.UtcNow
            };

            _Context.ProjectPosts.Add(post);
            await _Context.SaveChangesAsync();

            var response = MapToResponse(post);
            return CreatedAtAction(nameof(GetById), new { id = post.Id }, response);
        }
        [HttpGet]
        public async Task<ActionResult<List<ProjectPostResponse>>> GetAll()
        {
            var Posts= await _Context.ProjectPosts
                .AsTracking()
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();
            var response = Posts.Select(MapToResponse).ToList();
            return Ok(response);
        }
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ProjectPostResponse>> GetById(Guid id)
        {
            var post = await _Context.ProjectPosts
                .AsTracking()
                .FirstOrDefaultAsync(x => x.Id == id);
            if (post == null)
            {
                return NotFound();
            }
            return Ok(MapToResponse(post));
        }
        [HttpPatch("{id:guid}/status")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateProjectPostStatusRequest request)
        {
            if (!TryGetCurrentUser(out var currentUserId, out var isAdmin))
            {
                return Unauthorized();
            }

            var post = await _Context.ProjectPosts
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
            {
                return NotFound();
            }

            if (!CanManagePost(post, currentUserId, isAdmin))
            {
                return Forbid();
            }

            post.Status = request.Status;
            await _Context.SaveChangesAsync();

            return Ok(MapToResponse(post));
        }
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (!TryGetCurrentUser(out var currentUserId, out var isAdmin))
            {
                return Unauthorized();
            }

            var post = await _Context.ProjectPosts
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
            {
                return NotFound();
            }

            if (!CanManagePost(post, currentUserId, isAdmin))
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
            if (!TryGetCurrentUser(out var currentUserId, out var isAdmin))
            {
                return Unauthorized();
            }

            var post = await _Context.ProjectPosts
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
            {
                return NotFound();
            }

            if (!CanManagePost(post, currentUserId, isAdmin))
            {
                return Forbid();
            }

            if (request.Title != null)
            {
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

            if (request.RequiredSkills != null)
            {
                post.RequiredSkills = request.RequiredSkills
                    .Select(s => s.Trim())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .ToList();
            }

            await _Context.SaveChangesAsync();

            return Ok(MapToResponse(post));
        }
        private bool TryGetCurrentUser(out Guid userId, out bool isAdmin)
        {
            userId = Guid.Empty;
            isAdmin = false;

            var userIdHeader = Request.Headers["X-User-Id"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(userIdHeader) || !Guid.TryParse(userIdHeader, out userId))
            {
                return false;
            }

            var roleHeader = Request.Headers["X-User-Role"].FirstOrDefault();
            isAdmin = string.Equals(roleHeader?.Trim(), "Admin", StringComparison.OrdinalIgnoreCase);

            return true;
        }

        private static bool CanManagePost(ProjectPost post, Guid currentUserId, bool isAdmin)
        {
            return isAdmin || post.OwnerUserId == currentUserId;
        }
        private static ProjectPostResponse MapToResponse(ProjectPost post) => new()
        {
            Id = post.Id,
            OwnerUserId = post.OwnerUserId,
            Title = post.Title,
            CompetitionOrTopic = post.CompetitionOrTopic,
            Description = post.Description,
            RequiredSkills = post.RequiredSkills,
            Status = post.Status,
            CreatedAt = post.CreatedAt
        };
    }
}
