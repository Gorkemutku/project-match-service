using System.ComponentModel.DataAnnotations;

namespace ProjectMatch.Service.Contracts
{
    public class CreateProjectPostRequest
    {
        public string Title { get; set; } = string.Empty;
        public string CompetitionOrTopic { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateOnly? ApplicationDeadline { get; set; }

        [Required, MinLength(1), MaxLength(10)]
        public List<ProjectRoleRequest> Roles { get; set; } = new();
    }
}
