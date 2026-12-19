
using TaskManagement.Shared.DTOs;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Business.Services.Interfaces
{
    public interface IProjectService
    {
        Task<bool> HasAssignedWorkItemsAsync(int projectId, int teamMemberId, CancellationToken cancellationToken);

        Task<PagedResult<ProjectResponseDto>> GetProjectsAsync(
            int pageNumber,
            int pageSize,
            string userId,
            bool isAdmin,
            int? teamMemberId, string? search, string sortBy, bool descending, CancellationToken cancellationToken = default);

        Task<ProjectResponseDto?> GetProjectByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<ProjectResponseDto> CreateProjectAsync(CreateProjectDto dto, CancellationToken cancellationToken = default);

        Task<bool> UpdateProjectAsync(
            int id,
            UpdateProjectDto dto,
            string userId,
            bool isAdmin, CancellationToken cancellationToken = default);

        Task<bool> DeleteProjectAsync(int id, CancellationToken cancellationToken = default);
    }
}
