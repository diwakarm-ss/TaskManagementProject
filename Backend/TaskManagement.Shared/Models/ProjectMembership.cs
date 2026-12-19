using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Shared.Models
{
    public class ProjectMembership
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }

        public string UserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Role { get; set; } = string.Empty;

        public Project Project { get; set; } = null!;

    }
}
