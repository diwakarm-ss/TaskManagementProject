
using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Shared.DTOs.Auth
{
    public class RegisterRequestDto
    {
        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int TeamMemberId { get; set; }

        [Required]
        [TaskManagement.Shared.Validation.AllowedValues("Member", "ProjectManager")]
        public string Role { get; set; } = "Member";
    }
}
