
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Business.Repositories.Interfaces
{
    public interface ITeamMemberRepository
    {
        Task<PagedResult<TeamMember>> GetAllAsync(
            int pageNumber,
            int pageSize, string? search, string sortBy, bool descending, CancellationToken cancellationToken = default);

        Task<TeamMember?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<TeamMember> AddAsync(TeamMember teamMember, CancellationToken cancellationToken = default);

        Task UpdateAsync(TeamMember teamMember, CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
