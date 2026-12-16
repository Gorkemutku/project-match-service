namespace ProjectMatch.Service.Contracts
{
    public class UpdateProjectPostRequest
    {
        public string? Title { get; set; }=string.Empty;
        public string? CompetitionOrTopic { get; set; } = string.Empty;
        public string? Description { get; set; } = string.Empty;
        public List<string>? RequiredSkills { get; set; }=new();
    }
}
