namespace ProjectMatch.Service.Models
{
    public class ProjectPost
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid OwnerUserId { get; set; }
        public string OwnerName { get; set; } = string.Empty; // İlan anında token'dan kopyalanır.
        public string? ContactEmail { get; set; } // Yalnızca kabul edilen üyeler görür. Eski ilanlarda boş.
        public string Title { get; set; } = string.Empty;
        public string CompetitionOrTopic { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<ProjectRole> Roles { get; set; } = new();
        public DateOnly? ApplicationDeadline { get; set; } // Son başvuru günü (o gün dahil). null: süre sınırı yok.
        public ProjectPostStatus Status { get; set; } = ProjectPostStatus.Open;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool AcceptsApplications(DateOnly today) =>
            Status == ProjectPostStatus.Open && (ApplicationDeadline == null || today <= ApplicationDeadline);
    }
}
