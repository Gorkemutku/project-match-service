using System.ComponentModel.DataAnnotations;
using ProjectMatch.Service.Models;

namespace ProjectMatch.Service.Contracts
{
    public class UpdateProjectPostStatusRequest
    {
        [Required, EnumDataType(typeof(ProjectPostStatus))]
        public ProjectPostStatus? Status { get; set; }
    }
}
