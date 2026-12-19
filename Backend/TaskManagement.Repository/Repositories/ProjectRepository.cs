
using Microsoft.EntityFrameworkCore;
using TaskManagement.Business.Repositories.Interfaces;
using TaskManagement.Repository.Data;
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Repository.Repositories
{
    public class ProjectRepository : IProjectRepository
    {
        private readonly ApplicationDbContext _context;

        public ProjectRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<Project>> GetAllAsync(
            int pageNumber,
            int pageSize,
            string userId,
            bool isAdmin,
            int? teamMemberId, string? search, string sortBy, bool descending, CancellationToken cancellationToken = default)
        {
            var query = _context.Projects.AsNoTracking();

            if (teamMemberId is int assigneeId)
                query = query.Where(p => _context.WorkItems.Any(w => w.ProjectId == p.Id && w.AssignedToId == assigneeId));

            // ProjectManagers see their project memberships.
            else if (!isAdmin)
            {
                query = query.Where(p =>
                    _context.ProjectMemberships.Any(pm =>
                        pm.ProjectId == p.Id &&
                        pm.UserId == userId &&
                        pm.Role == "ProjectManager"));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                query = query.Where(p => p.Name.ToLower().Contains(term) ||
                    (p.Description != null && p.Description.ToLower().Contains(term)));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var sorted = (sortBy, descending) switch
            {
                ("name", false) => query.OrderBy(p => p.Name),
                ("name", true) => query.OrderByDescending(p => p.Name),
                ("createdat", false) => query.OrderBy(p => p.CreatedAtUtc),
                ("createdat", true) => query.OrderByDescending(p => p.CreatedAtUtc),
                (_, true) => query.OrderByDescending(p => p.Id),
                _ => query.OrderBy(p => p.Id)
            };

            var items = await sorted
                .ThenBy(p => p.Id)
                .Skip((int)Math.Min((long)(pageNumber - 1) * pageSize, totalCount))
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<Project>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(
                    (double)totalCount / pageSize)
            };
        }

        public Task<bool> HasAssignedWorkItemsAsync(int projectId, int teamMemberId, CancellationToken cancellationToken) =>
            _context.WorkItems.AnyAsync(w => w.ProjectId == projectId && w.AssignedToId == teamMemberId, cancellationToken);

        public async Task<Project?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        }

        public async Task<Project> AddAsync(Project project, CancellationToken cancellationToken = default)
        {
            await _context.Projects.AddAsync(project, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return project;
        }

        public async Task UpdateAsync(Project project, CancellationToken cancellationToken = default)
        {
            _context.Projects.Update(project);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var project = await _context.Projects.FindAsync(new object[] { id }, cancellationToken);

            if (project == null)
                return false;

            _context.Projects.Remove(project);
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }

    }
}
