using System.ComponentModel.DataAnnotations;

namespace ProjectMatch.Service.Contracts
{
    public class UpdateProjectPostRequest
    {
        // null = "bu alan gönderilmedi, dokunma". Varsayılan değer verilirse gönderilmeyen alan silinir.
        public string? Title { get; set; }
        public string? CompetitionOrTopic { get; set; }
        public string? Description { get; set; }
        [EmailAddress, MaxLength(254)]
        public string? ContactEmail { get; set; }

        public DateOnly? ApplicationDeadline { get; set; }

        // null "dokunma" demek olduğu için tarihi kaldırmak ayrıca belirtilir.
        public bool RemoveApplicationDeadline { get; set; }

        // Gönderilirse ilanın yeni rol listesidir: Id'si olan güncellenir, Id'siz eklenir, listede olmayan silinir.
        [MinLength(1), MaxLength(10)]
        public List<ProjectRoleRequest>? Roles { get; set; }
    }
}
