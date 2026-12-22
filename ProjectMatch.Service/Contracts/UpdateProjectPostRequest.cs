namespace ProjectMatch.Service.Contracts
{
    public class UpdateProjectPostRequest
    {
        // null = "bu alan gönderilmedi, dokunma". Varsayılan değer verilirse gönderilmeyen alan silinir.
        public string? Title { get; set; }
        public string? CompetitionOrTopic { get; set; }
        public string? Description { get; set; }
        public List<string>? RequiredSkills { get; set; }
    }
}
