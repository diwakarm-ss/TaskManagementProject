
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Business.Repositories.Interfaces
{
    public interface IProjectRepository
    {
        Task<bool> HasAssignedWorkItemsAsync(int projectId, int teamMemberId, CancellationToken cancellationToken);

        Task<PagedResult<Project>> GetAllAsync(
            int pageNumber,
            int pageSize,
            string userId,
            bool isAdmin,
            int? teamMemberId, string? search, string sortBy, bool descending, CancellationToken cancellationToken = default);

        Task<Project?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<Project> AddAsync(Project project, CancellationToken cancellationToken = default);

        Task UpdateAsync(Project project, CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);

    }
}
