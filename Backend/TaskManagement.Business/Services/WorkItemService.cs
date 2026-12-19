
using TaskManagement.Business.Repositories.Interfaces;
using TaskManagement.Business.Services.Interfaces;
using TaskManagement.Shared.DTOs;
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Business.Services
{
    public class WorkItemService : IWorkItemService
    {
        private readonly IWorkItemRepository _workItemRepository;
        private readonly ICacheService _cacheService;

        public WorkItemService(
            IWorkItemRepository workItemRepository,
            ICacheService cacheService)
        {
            _workItemRepository = workItemRepository;
            _cacheService = cacheService;
        }

        // Get all work items
        public async Task<PagedResult<WorkItemResponseDto>> GetWorkItemsAsync(
            int pageNumber,
            int pageSize,
            string? status,
            string? priority,
            int? assignedToId,
            DateTime? dueDateFrom,
            DateTime? dueDateTo,
            string? search, int? projectId, string? userId, string? role, string sortBy, bool descending, CancellationToken cancellationToken = default)
        {
            var result = await _workItemRepository.GetAllAsync(
                pageNumber,
                pageSize,
                status,
                priority,
                assignedToId,
                dueDateFrom,
                dueDateTo,
                search, projectId, userId, role, sortBy, descending, cancellationToken);

            var response = new PagedResult<WorkItemResponseDto>
            {
                Items = result.Items.Select(MapToResponse).ToList(),

                PageNumber = result.PageNumber,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount,
                TotalPages = result.TotalPages
            };

            return response;
        }

        // Get work item by ID
        public async Task<WorkItemResponseDto?> GetWorkItemByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var workItem = await _workItemRepository.GetByIdAsync(id, cancellationToken);

            if (workItem == null)
                return null;

            return MapToResponse(workItem);
        }

        // Create work item
        public async Task<WorkItemResponseDto> CreateWorkItemAsync(
            CreateWorkItemDto dto, CancellationToken cancellationToken = default)
        {
            var workItem = new WorkItem
            {
                ProjectId = dto.ProjectId,
                AssignedToId = dto.AssignedToId,
                Title = dto.Title,
                Description = dto.Description,
                Status = dto.Status.ToLowerInvariant(),
                Priority = dto.Priority.ToLowerInvariant(),
                DueDate = dto.DueDate,
                CreatedAtUtc = DateTime.UtcNow
            };

            await _workItemRepository.AddAsync(workItem, cancellationToken);

            await InvalidateSummaryCacheAsync(workItem.ProjectId);

            return MapToResponse(workItem);
        }

        // Update work item
        public async Task<bool> UpdateWorkItemAsync(
            int id,
            UpdateWorkItemDto dto, CancellationToken cancellationToken = default)
        {
            var workItem = await _workItemRepository.GetByIdAsync(id, cancellationToken);

            if (workItem == null)
                return false;

            var oldProjectId = workItem.ProjectId;

            workItem.ProjectId = dto.ProjectId;
            workItem.AssignedToId = dto.AssignedToId;
            workItem.Title = dto.Title;
            workItem.Description = dto.Description;
            workItem.Status = dto.Status.ToLowerInvariant();
            workItem.Priority = dto.Priority.ToLowerInvariant();
            workItem.DueDate = dto.DueDate;
            workItem.UpdatedAtUtc = DateTime.UtcNow;

            await _workItemRepository.UpdateAsync(workItem, cancellationToken);


            await InvalidateSummaryCacheAsync(oldProjectId);

            if (oldProjectId != workItem.ProjectId)
                await InvalidateSummaryCacheAsync(workItem.ProjectId);

            return true;
        }

        public async Task<bool> UpdateStatusAsync(int id, string status, CancellationToken cancellationToken = default)
        {
            var item = await _workItemRepository.GetByIdAsync(id, cancellationToken);
            if (item == null)
                return false;

            item.Status = status.ToLowerInvariant();
            item.UpdatedAtUtc = DateTime.UtcNow;
            await _workItemRepository.UpdateAsync(item, cancellationToken);
            await InvalidateSummaryCacheAsync(item.ProjectId);
            return true;
        }

        // Delete work item
        public async Task<bool> DeleteWorkItemAsync(int id, CancellationToken cancellationToken = default)
        {
            var workItem = await _workItemRepository.GetByIdAsync(id, cancellationToken);

            if (workItem == null)
                return false;

            var projectId = workItem.ProjectId;

            var isDeleted = await _workItemRepository.DeleteAsync(id, cancellationToken);

            if (!isDeleted)
                return false;


            await InvalidateSummaryCacheAsync(projectId);

            return true;
        }

        // Get project summary
        public async Task<ProjectSummaryDto?> GetProjectSummaryAsync(
            int projectId, int? assignedToId, CancellationToken cancellationToken = default)
        {
            if (assignedToId.HasValue)
                return await _workItemRepository.GetProjectSummaryAsync(projectId, assignedToId, cancellationToken);

            var version =  await _cacheService.GetAsync<Guid>($"training:project-summary-version:{projectId}");
            var cacheKey = 
                $"training:projects:summary:v3:{projectId}:{version}:{DateTime.UtcNow:yyyyMMdd}";

            var cachedData =
                await _cacheService.GetAsync<ProjectSummaryDto>(cacheKey);

            if (cachedData != null)
                return cachedData;

            var summary =
                await _workItemRepository.GetProjectSummaryAsync(projectId, null, cancellationToken);

            if (summary == null)
                return null;

            await _cacheService.SetAsync(cacheKey, summary);

            return summary;
        }

        // Map WorkItem to response DTO
        private static WorkItemResponseDto MapToResponse(WorkItem workItem)
        {
            return new WorkItemResponseDto
            {
                Id = workItem.Id,
                ProjectId = workItem.ProjectId,
                AssignedToId = workItem.AssignedToId,
                Title = workItem.Title,
                Description = workItem.Description,
                Status = workItem.Status,
                Priority = workItem.Priority,
                DueDate = workItem.DueDate,
                CreatedAtUtc = workItem.CreatedAtUtc,
                UpdatedAtUtc = workItem.UpdatedAtUtc
            };
        }

        // Invalidate project summary cache
        private async Task InvalidateSummaryCacheAsync(int projectId)
        {
            await _cacheService.SetAsync(
                $"training:project-summary-version:{projectId}", Guid.NewGuid());
        }
    }
}
