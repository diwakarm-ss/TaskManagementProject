
using TaskManagement.Shared.DTOs;
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Business.Repositories.Interfaces
{
    public interface IWorkItemRepository
    {
        Task<PagedResult<WorkItem>> GetAllAsync(
            int pageNumber,
            int pageSize,
            string? status,
            string? priority,
            int? assignedToId,
            DateTime? dueDateFrom,
            DateTime? dueDateTo,
            string? search, int? projectId, string? userId, string? role, string sortBy, bool descending, CancellationToken cancellationToken = default);

        Task<ProjectSummaryDto?> GetProjectSummaryAsync(int projectId, int? assignedToId, CancellationToken cancellationToken = default);

        Task<WorkItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<WorkItem> AddAsync(WorkItem workItem, CancellationToken cancellationToken = default);

        Task UpdateAsync(WorkItem workItem, CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
