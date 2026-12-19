using TaskManagement.Shared.DTOs;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Business.Services.Interfaces
{
    public interface IWorkItemService
    {
        Task<ProjectSummaryDto?> GetProjectSummaryAsync(int projectId, int? assignedToId, CancellationToken cancellationToken = default);

        Task<PagedResult<WorkItemResponseDto>> GetWorkItemsAsync(
            int pageNumber,
            int pageSize,
            string? status,
            string? priority,
            int? assignedToId,
            DateTime? dueDateFrom,
            DateTime? dueDateTo,
            string? search, int? projectId, string? userId, string? role, string sortBy, bool descending, CancellationToken cancellationToken = default);

        Task<WorkItemResponseDto?> GetWorkItemByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<WorkItemResponseDto> CreateWorkItemAsync(CreateWorkItemDto dto, CancellationToken cancellationToken = default);

        Task<bool> UpdateWorkItemAsync(int id, UpdateWorkItemDto dto, CancellationToken cancellationToken = default);

        Task<bool> UpdateStatusAsync(int id, string status, CancellationToken cancellationToken = default);

        Task<bool> DeleteWorkItemAsync(int id, CancellationToken cancellationToken = default);
    }
}
