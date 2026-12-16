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
        public async Task<ActionResult<ProjectPostResponse>> UpdateStatus(Guid id, [FromBody] UpdateProjectPostStatusRequest request)
        {
            var normalizedStatus = request.Status.Trim().ToUpperInvariant();
            if (normalizedStatus != "OPEN" && normalizedStatus != "CLOSED")
            {
                return BadRequest("Geçersiz durum değeri. 'OPEN' veya 'CLOSED' olmalıdır.");
            }
            var post= await _Context.ProjectPosts
                .FirstOrDefaultAsync(x => x.Id == id);
            if (post == null)
            {
                return NotFound();
            }
            post.Status = normalizedStatus;
            await _Context.SaveChangesAsync();
            return Ok(MapToResponse(post));
        }
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var post = await _Context.ProjectPosts
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
            {
                return NotFound();
            }

            _Context.ProjectPosts.Remove(post);
            await _Context.SaveChangesAsync();

            return NoContent();
        }
        [HttpPut("{id:guid}")]
        public async Task<ActionResult<ProjectPostResponse>> Update(
    Guid id,
    [FromBody] UpdateProjectPostRequest request)
        {
            var post = await _Context.ProjectPosts
                .FirstOrDefaultAsync(x => x.Id == id);

            if (post == null)
            {
                return NotFound();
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
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => s.Trim())
                    .ToList();
            }

            await _Context.SaveChangesAsync();

            return Ok(MapToResponse(post));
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
