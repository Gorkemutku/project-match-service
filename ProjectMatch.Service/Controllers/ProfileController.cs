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
    [Route("api/profiles")]
    public class ProfileController : ControllerBase
    {
        private readonly ProjectMatchDbContext _Context;
        public ProfileController(ProjectMatchDbContext context)
        {
            _Context = context;
        }

        private Guid CurrentUserId => Guid.Parse(User.FindFirst("sub")!.Value);
        private string CurrentUserName => User.FindFirst("name")!.Value;

        [HttpGet("me")]
        public async Task<ActionResult<ProfileResponse>> GetMine()
        {
            var userId = CurrentUserId;
            var profile = await _Context.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);

            // "Kullanıcı kaydoldu" mesajı henüz ulaşmadıysa hata yerine boş profil göster.
            return MapToResponse(profile ?? new StudentProfile { UserId = userId, FullName = CurrentUserName });
        }

        [HttpGet("{userId:guid}")]
        public async Task<ActionResult<ProfileResponse>> GetByUserId(Guid userId)
        {
            var profile = await _Context.StudentProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);
            return profile == null ? NotFound("Profil bulunamadı.") : MapToResponse(profile);
        }

        [HttpPut("me")]
        public async Task<ActionResult<ProfileResponse>> UpdateMine([FromBody] UpdateProfileRequest request)
        {
            var userId = CurrentUserId;
            var profile = await _Context.StudentProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

            if (profile == null)
            {
                profile = new StudentProfile { UserId = userId, FullName = CurrentUserName };
                _Context.StudentProfiles.Add(profile);
            }

            profile.Department = request.Department.Trim();
            profile.About = request.About.Trim();
            profile.Skills = request.Skills
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            try
            {
                await _Context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return Conflict("Profiliniz az önce oluşturuldu, tekrar kaydedin.");
            }

            return MapToResponse(profile);
        }

        private static ProfileResponse MapToResponse(StudentProfile profile) => new()
        {
            UserId = profile.UserId,
            FullName = profile.FullName,
            Department = profile.Department,
            Skills = profile.Skills,
            About = profile.About
        };
    }
}
