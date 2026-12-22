using System.ComponentModel.DataAnnotations;

namespace ProjectMatch.Service.Contracts
{
    public class ProjectRoleRequest
    {
        // Yalnızca güncellemede: var olan rolün Id'si. Boşsa yeni rol eklenir.
        public Guid? Id { get; set; }

        [Required, StringLength(100, MinimumLength = 2)]
        public string Title { get; set; } = string.Empty;

        public List<string> RequiredSkills { get; set; } = new();

        [Range(1, 20)]
        public int Capacity { get; set; } = 1;
    }

    public class UpdateRoleStatusRequest
    {
        [Required]
        public bool? IsClosed { get; set; }
    }

    public class ProjectRoleResponse
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public List<string> RequiredSkills { get; set; } = new();
        public int Capacity { get; set; }
        public int AcceptedCount { get; set; }
        public bool IsClosed { get; set; }
        public bool AcceptsApplications { get; set; }
    }
}
