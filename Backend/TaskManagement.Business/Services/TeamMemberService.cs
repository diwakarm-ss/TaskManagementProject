
using TaskManagement.Business.Repositories.Interfaces;
using TaskManagement.Business.Services.Interfaces;
using TaskManagement.Shared.DTOs;
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Business.Services
{
    public class TeamMemberService : ITeamMemberService
    {
        private readonly ITeamMemberRepository _teamMemberRepository;

        public TeamMemberService(
            ITeamMemberRepository teamMemberRepository)
        {
            _teamMemberRepository = teamMemberRepository;
        }

        // Get all team members
        public async Task<PagedResult<TeamMemberResponseDto>> GetTeamMembersAsync(
            int pageNumber,
            int pageSize, string? search, string sortBy, bool descending, CancellationToken cancellationToken = default)
        {
            var result = await _teamMemberRepository.GetAllAsync(
                pageNumber,
                pageSize, search, sortBy, descending, cancellationToken);

            var response = new PagedResult<TeamMemberResponseDto>
            {
                Items = result.Items.Select(t => new TeamMemberResponseDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    Email = t.Email
                }).ToList(),

                PageNumber = result.PageNumber,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount,
                TotalPages = result.TotalPages
            };

            return response;
        }

        // Get team member by ID
        public async Task<TeamMemberResponseDto?> GetTeamMemberByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var member = await _teamMemberRepository.GetByIdAsync(id, cancellationToken);

            if (member == null)
                return null;

            return new TeamMemberResponseDto
            {
                Id = member.Id,
                Name = member.Name,
                Email = member.Email
            };
        }

        // Create team member
        public async Task<TeamMemberResponseDto> CreateTeamMemberAsync(
            CreateTeamMemberDto dto, CancellationToken cancellationToken = default)
        {
            var member = new TeamMember
            {
                Name = dto.Name,
                Email = dto.Email
            };

            await _teamMemberRepository.AddAsync(member, cancellationToken);

            return new TeamMemberResponseDto
            {
                Id = member.Id,
                Name = member.Name,
                Email = member.Email
            };
        }

        // Update team member
        public async Task<bool> UpdateTeamMemberAsync(
            int id,
            UpdateTeamMemberDto dto, CancellationToken cancellationToken = default)
        {
            var member = await _teamMemberRepository.GetByIdAsync(id, cancellationToken);

            if (member == null)
                return false;

            member.Name = dto.Name;
            member.Email = dto.Email;

            await _teamMemberRepository.UpdateAsync(member, cancellationToken);

            return true;
        }

        // Delete team member
        public async Task<bool> DeleteTeamMemberAsync(int id, CancellationToken cancellationToken = default)
        {
            var isDeleted = await _teamMemberRepository.DeleteAsync(id, cancellationToken);

            if (!isDeleted)
                return false;

            return true;
        }

    }
}
