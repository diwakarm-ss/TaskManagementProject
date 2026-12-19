using System.ComponentModel.DataAnnotations;
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Validation;

namespace TaskManagement.Shared.DTOs;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class UpdateWorkItemStatusDto
{
    [Required]
    [AllowedValuesIgnoreCase(WorkItemValues.Pending, WorkItemValues.InProgress, WorkItemValues.Completed,
        ErrorMessage = WorkItemValues.StatusError)]
    public string Status { get; set; } = string.Empty;
}
