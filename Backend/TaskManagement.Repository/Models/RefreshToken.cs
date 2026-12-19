
using System.ComponentModel.DataAnnotations;
using TaskManagement.Repository.Models;

namespace TaskManagement.Repository.Models
{
    public class RefreshToken
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(64)]
        public string TokenHash { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime ExpiresAtUtc { get; set; }

        public DateTime? RevokedAtUtc { get; set; }

        [MaxLength(64)]
        public string? ReplacedByTokenHash { get; set; }

        public ApplicationUser? User { get; set; }
    }
}
