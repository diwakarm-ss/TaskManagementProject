
namespace TaskManagement.Shared.DTOs
{
    public class ProjectResponseDto
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public DateTime CreatedAtUtc { get; set; }
    }
}
