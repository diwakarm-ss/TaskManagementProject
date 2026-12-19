
using System.ComponentModel.DataAnnotations;
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Validation;
namespace TaskManagement.Shared.DTOs
{
    public class CreateWorkItemDto
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int ProjectId { get; set; }

        public int? AssignedToId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }


        [AllowedValuesIgnoreCase(WorkItemValues.Pending, WorkItemValues.InProgress, WorkItemValues.Completed,
    ErrorMessage = WorkItemValues.StatusError)]

        public string Status { get; set; } = WorkItemValues.Pending;

        [AllowedValuesIgnoreCase(WorkItemValues.Low, WorkItemValues.Medium, WorkItemValues.High,
    ErrorMessage = WorkItemValues.PriorityError)]
        public string Priority { get; set; } = WorkItemValues.Medium;

        public DateTime? DueDate { get; set; }
    }
}
