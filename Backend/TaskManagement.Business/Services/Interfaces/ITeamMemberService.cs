using TaskManagement.Shared.DTOs;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Business.Services.Interfaces
{
    public interface ITeamMemberService
    {
        Task<PagedResult<TeamMemberResponseDto>> GetTeamMembersAsync(
            int pageNumber,
            int pageSize, string? search, string sortBy, bool descending, CancellationToken cancellationToken = default);

        Task<TeamMemberResponseDto?> GetTeamMemberByIdAsync(int id, CancellationToken cancellationToken = default);

        Task<TeamMemberResponseDto> CreateTeamMemberAsync(
            CreateTeamMemberDto dto, CancellationToken cancellationToken = default);

        Task<bool> UpdateTeamMemberAsync(
            int id,
            UpdateTeamMemberDto dto, CancellationToken cancellationToken = default);

        Task<bool> DeleteTeamMemberAsync(int id, CancellationToken cancellationToken = default);
    }
}
