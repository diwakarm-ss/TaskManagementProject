
using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Shared.Models
{
    public class TeamMember
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }
}
