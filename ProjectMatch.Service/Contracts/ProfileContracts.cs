using System.ComponentModel.DataAnnotations;

namespace ProjectMatch.Service.Contracts
{
    public class UpdateProfileRequest
    {
        [Required, StringLength(100, MinimumLength = 2)]
        public string Department { get; set; } = string.Empty;

        [Required, MaxLength(30)]
        public List<string> Skills { get; set; } = new();

        [Required(AllowEmptyStrings = true), MaxLength(1000)]
        public string About { get; set; } = string.Empty;
    }

    public class ProfileResponse
    {
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public List<string> Skills { get; set; } = new();
        public string About { get; set; } = string.Empty;
    }
}
