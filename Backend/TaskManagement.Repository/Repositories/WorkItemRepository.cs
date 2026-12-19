
using Microsoft.EntityFrameworkCore;
using TaskManagement.Business.Repositories.Interfaces;
using TaskManagement.Repository.Data;
using TaskManagement.Shared.DTOs;
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Repository.Repositories
{
    public class WorkItemRepository : IWorkItemRepository
    {
        private readonly ApplicationDbContext _context;

        public WorkItemRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        // Get all work items
        public async Task<PagedResult<WorkItem>> GetAllAsync(
            int pageNumber,
            int pageSize,
            string? status,
            string? priority,
            int? assignedToId,
            DateTime? dueDateFrom,
            DateTime? dueDateTo,
            string? search, int? projectId, string? userId, string? role, string sortBy, bool descending, CancellationToken cancellationToken = default)
        {
            var query = _context.WorkItems.AsNoTracking();

            if (projectId.HasValue)
                query = query.Where(w => w.ProjectId == projectId.Value);

            if (userId != null)
                query = query.Where(w => _context.ProjectMemberships.Any(m =>
                    m.ProjectId == w.ProjectId && m.UserId == userId && m.Role == role));

            // Status filter
            if (!string.IsNullOrWhiteSpace(status))
            {
                var statusFilter = status.Trim().ToLower();

                query = query.Where(w =>
                    w.Status.ToLower() == statusFilter);
            }

            // Priority filter
            if (!string.IsNullOrWhiteSpace(priority))
            {
                var priorityFilter = priority.Trim().ToLower();

                query = query.Where(w =>
                    w.Priority.ToLower() == priorityFilter);
            }

            // Assignee filter
            if (assignedToId.HasValue)
            {
                query = query.Where(w =>
                    w.AssignedToId == assignedToId.Value);
            }

            // Due date range filter
            if (dueDateFrom.HasValue)
            {
                query = query.Where(w =>
                    w.DueDate >= dueDateFrom.Value);
            }

            if (dueDateTo.HasValue)
            {
                query = query.Where(w =>
                    w.DueDate <= dueDateTo.Value);
            }

            // Search titles and descriptions
            if (!string.IsNullOrWhiteSpace(search))
            {
                var searchTerm = search.Trim().ToLowerInvariant();

                query = query.Where(w =>
                    w.Title.ToLower().Contains(searchTerm) || (w.Description != null && w.Description.ToLower().Contains(searchTerm)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var sorted = (sortBy, descending) switch
            {
                ("title", false) => query.OrderBy(w => w.Title),
                ("title", true) => query.OrderByDescending(w => w.Title),
                ("status", false) => query.OrderBy(w => w.Status),
                ("status", true) => query.OrderByDescending(w => w.Status),
                ("priority", false) => query.OrderBy(w => w.Priority.ToLower() == "high" ? 3 : w.Priority.ToLower() == "medium" ? 2 : 1),
                ("priority", true) => query.OrderByDescending(w => w.Priority.ToLower() == "high" ? 3 : w.Priority.ToLower() == "medium" ? 2 : 1),
                ("duedate", false) => query.OrderBy(w => w.DueDate == null).ThenBy(w => w.DueDate),
                ("duedate", true) => query.OrderBy(w => w.DueDate == null).ThenByDescending(w => w.DueDate),
                (_, false) => query.OrderBy(w => w.CreatedAtUtc),
                _ => query.OrderByDescending(w => w.CreatedAtUtc)
            };

            var items = await sorted
                .ThenBy(w => w.Id)
                .Skip((int)Math.Min((long)(pageNumber - 1) * pageSize, totalCount))
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<WorkItem>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(
                    (double)totalCount / pageSize)
            };
        }

        // Get work item by ID
        public async Task<WorkItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.WorkItems.FindAsync(new object[] { id }, cancellationToken);
        }

        // Add work item
        public async Task<WorkItem> AddAsync(WorkItem workItem, CancellationToken cancellationToken = default)
        {
            await _context.WorkItems.AddAsync(workItem, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return workItem;
        }

        // Update work item
        public async Task UpdateAsync(WorkItem workItem, CancellationToken cancellationToken = default)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }

        // Delete work item
        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var workItem = await _context.WorkItems.FindAsync(new object[] { id }, cancellationToken);

            if (workItem == null)
                return false;

            _context.WorkItems.Remove(workItem);
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }

        // Get project summary
        public async Task<ProjectSummaryDto?> GetProjectSummaryAsync(
            int projectId, int? assignedToId, CancellationToken cancellationToken = default)
        {
            if (!await _context.Projects.AnyAsync(p => p.Id == projectId, cancellationToken))
                return null;

            var today = DateTime.UtcNow.Date;

            return await _context.WorkItems
                .Where(w => w.ProjectId == projectId && (!assignedToId.HasValue || w.AssignedToId == assignedToId))
                .GroupBy(w => w.ProjectId)
                .Select(g => new ProjectSummaryDto
                {
                    ProjectId = projectId,
                    Total = g.Count(),
                    Pending = g.Count(w => w.Status == WorkItemValues.Pending.ToLowerInvariant()),
                    InProgress = g.Count(w => w.Status == WorkItemValues.InProgress.ToLowerInvariant()),
                    Completed = g.Count(w => w.Status == WorkItemValues.Completed.ToLowerInvariant()),
                    Overdue = g.Count(w =>
                        w.DueDate < today &&
                        w.Status != WorkItemValues.Completed.ToLowerInvariant())
                })
                .FirstOrDefaultAsync(cancellationToken)
                ?? new ProjectSummaryDto
                {
                    ProjectId = projectId,
                    Total = 0,
                    Pending = 0,
                    InProgress = 0,
                    Completed = 0,
                    Overdue = 0
                };
        }
    }
}
