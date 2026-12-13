namespace ProjectMatch.Service.Contracts
{
    public class ProjectPostResponse
    {
        public Guid Id { get; set; }
        public Guid OwnerUserId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CompetitionOrTopic { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> RequiredSkills { get; set; } = new();
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
