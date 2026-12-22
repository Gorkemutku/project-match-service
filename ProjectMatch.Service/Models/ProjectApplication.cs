using System.Text.Json.Serialization;

namespace ProjectMatch.Service.Models
{
    [JsonConverter(typeof(JsonStringEnumConverter<ApplicationStatus>))]
    public enum ApplicationStatus
    {
        Pending,
        Accepted,
        Rejected,
        Removed // Kabul edilmişti, ilan sahibi ekipten çıkardı
    }

    // Bir öğrencinin tek bir role başvurusu. İki role başvuran kişinin iki kaydı olur.
    public class ProjectApplication
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid ProjectRoleId { get; set; }
        public ProjectRole? Role { get; set; }

        public Guid ApplicantUserId { get; set; }
        public string ApplicantName { get; set; } = string.Empty; // Başvuru anında token'dan kopyalanır.
        public string Message { get; set; } = string.Empty;
        public string ContactEmail { get; set; } = string.Empty; // İlan sahibi ancak kabul edince görür.

        public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
