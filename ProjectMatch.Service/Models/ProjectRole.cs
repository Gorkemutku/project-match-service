namespace ProjectMatch.Service.Models
{
    // İlanda aranan bir rol. Örnek: "Frontend geliştirici", React, 1 kişi.
    public class ProjectRole
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ProjectPostId { get; set; }
        public ProjectPost? ProjectPost { get; set; }

        public string Title { get; set; } = string.Empty;
        public List<string> RequiredSkills { get; set; } = new();
        public int Capacity { get; set; } // Kaç kişi aranıyor
        public int SortOrder { get; set; } // Roller ilanda yazıldığı sırayla gösterilsin.
    }
}
