namespace ProjectMatch.Service.Models
{
    public class ProjectPost
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid OwnerUserId { get; set; }
        public string OwnerName { get; set; } = string.Empty; // İlan anında token'dan kopyalanır.
        public string Title { get; set; } = string.Empty;
        public string CompetitionOrTopic { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> RequiredSkills { get; set; } = new();
        public ProjectPostStatus Status { get; set; } = ProjectPostStatus.Open;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
