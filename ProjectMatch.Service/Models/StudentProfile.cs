namespace ProjectMatch.Service.Models
{
    public class StudentProfile
    {
        public Guid UserId { get; set; } // Identity'deki kullanıcı kimliği; aynı zamanda birincil anahtar.
        public string FullName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public List<string> Skills { get; set; } = new();
        public string About { get; set; } = string.Empty;
    }
}
