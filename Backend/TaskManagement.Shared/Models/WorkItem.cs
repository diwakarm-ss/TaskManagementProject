
namespace TaskManagement.Shared.Models
{
    public class WorkItem
    {
        public int Id { get; set; }

        public int ProjectId { get; set; }
        public int? AssignedToId { get; set; }

        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }

        public string Status { get; set; } = WorkItemValues.Pending;
        public string Priority { get; set; } = WorkItemValues.Medium;

        public DateTime? DueDate { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAtUtc { get; set; }

        public Project Project { get; set; } = null!;
        public TeamMember? AssignedTo { get; set; }
    }
}
