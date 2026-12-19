
namespace TaskManagement.Shared.DTOs
{
    public class WorkItemResponseDto
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }

        public int? AssignedToId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string Status { get; set; } = string.Empty;

        public string Priority { get; set; } = string.Empty;

        public DateTime? DueDate { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public DateTime? UpdatedAtUtc { get; set; }
    }
}
