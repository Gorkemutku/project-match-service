using System.ComponentModel.DataAnnotations;
using ProjectMatch.Service.Models;

namespace ProjectMatch.Service.Contracts
{
    public class CreateApplicationRequest
    {
        [Required, StringLength(1000, MinimumLength = 10)]
        public string Message { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(254)]
        public string ContactEmail { get; set; } = string.Empty;
    }

    // İlan sahibinin gördüğü başvuru.
    public class IncomingApplicationResponse
    {
        public Guid Id { get; set; }
        public Guid RoleId { get; set; }
        public string RoleTitle { get; set; } = string.Empty;
        public Guid ApplicantUserId { get; set; }
        public string ApplicantName { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? ContactEmail { get; set; } // Kabul edilmeden önce null
        public ApplicationStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Başvuran kişinin gördüğü başvuru.
    public class MyApplicationResponse
    {
        public Guid Id { get; set; }
        public Guid PostId { get; set; }
        public string PostTitle { get; set; } = string.Empty;
        public Guid RoleId { get; set; }
        public string RoleTitle { get; set; } = string.Empty;
        public string OwnerName { get; set; } = string.Empty;
        public string? OwnerContactEmail { get; set; } // Kabul edilmeden önce null
        public string Message { get; set; } = string.Empty;
        public ApplicationStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
