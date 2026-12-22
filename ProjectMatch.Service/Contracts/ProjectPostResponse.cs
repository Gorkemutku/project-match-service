using ProjectMatch.Service.Models;

namespace ProjectMatch.Service.Contracts
{
    public class ProjectPostResponse
    {
        public Guid Id { get; set; }
        public Guid OwnerUserId { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string CompetitionOrTopic { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? ContactEmail { get; set; } // Yalnızca ilan sahibine döner
        public DateOnly? ApplicationDeadline { get; set; }
        public bool AcceptsApplications { get; set; }
        public List<ProjectRoleResponse> Roles { get; set; } = new();
        public ProjectPostStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
