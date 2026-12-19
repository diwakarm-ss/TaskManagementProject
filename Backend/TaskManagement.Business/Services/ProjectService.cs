
using TaskManagement.Business.Repositories.Interfaces;
using TaskManagement.Business.Services.Interfaces;
using TaskManagement.Shared.DTOs;
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Business.Services
{
    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _projectRepository;
        private readonly IProjectMembershipRepository _memberships;

        public ProjectService(
            IProjectRepository projectRepository,
            IProjectMembershipRepository memberships)
        {
            _projectRepository = projectRepository;
            _memberships = memberships;
        }

        public Task<bool> HasAssignedWorkItemsAsync(int projectId, int teamMemberId, CancellationToken cancellationToken) =>
            _projectRepository.HasAssignedWorkItemsAsync(projectId, teamMemberId, cancellationToken);

        // Get all projects
        public async Task<PagedResult<ProjectResponseDto>> GetProjectsAsync(
            int pageNumber,
            int pageSize,
            string userId,
            bool isAdmin,
            int? teamMemberId, string? search, string sortBy, bool descending, CancellationToken cancellationToken = default)
        {
            var result = await _projectRepository.GetAllAsync(
                pageNumber,
                pageSize,
                userId,
                isAdmin,
                teamMemberId, search, sortBy, descending, cancellationToken);

            var response = new PagedResult<ProjectResponseDto>
            {
                Items = result.Items.Select(p => new ProjectResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    CreatedAtUtc = p.CreatedAtUtc
                }).ToList(),

                PageNumber = result.PageNumber,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount,
                TotalPages = result.TotalPages
            };

            return response;
        }

        // Get project by ID
        public async Task<ProjectResponseDto?> GetProjectByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var project = await _projectRepository.GetByIdAsync(id, cancellationToken);

            if (project == null)
                return null;

            return new ProjectResponseDto
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                CreatedAtUtc = project.CreatedAtUtc
            };
        }

        // Create project
        public async Task<ProjectResponseDto> CreateProjectAsync(
            CreateProjectDto dto, CancellationToken cancellationToken = default)
        {
            var project = new Project
            {
                Name = dto.Name,
                Description = dto.Description
            };

            await _projectRepository.AddAsync(project, cancellationToken);

            return new ProjectResponseDto
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                CreatedAtUtc = project.CreatedAtUtc
            };
        }

        // Update project
        public async Task<bool> UpdateProjectAsync(
            int id,
            UpdateProjectDto dto,
            string userId,
            bool isAdmin, CancellationToken cancellationToken = default)
        {
            var project = await _projectRepository.GetByIdAsync(id, cancellationToken);

            if (project == null)
                return false;

            if (!isAdmin)
            {
                var isManager =
                    await _memberships.HasRoleAsync(
                        id, userId, "ProjectManager", cancellationToken);

                if (!isManager)
                {
                    throw new UnauthorizedAccessException(
                        "You are not authorized to update this project.");
                }
            }

            project.Name = dto.Name;
            project.Description = dto.Description;

            await _projectRepository.UpdateAsync(project, cancellationToken);

            return true;
        }

        // Delete project
        public async Task<bool> DeleteProjectAsync(int id, CancellationToken cancellationToken = default)
        {
            var isDeleted = await _projectRepository.DeleteAsync(id, cancellationToken);

            return isDeleted;
        }
    }
}
