
using Microsoft.EntityFrameworkCore;
using TaskManagement.Business.Repositories.Interfaces;
using TaskManagement.Repository.Data;
using TaskManagement.Shared.Models;
using TaskManagement.Shared.Pagination;

namespace TaskManagement.Repository.Repositories
{
    public class TeamMemberRepository : ITeamMemberRepository
    {
        private readonly ApplicationDbContext _context;

        public TeamMemberRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<TeamMember>> GetAllAsync(
            int pageNumber,
            int pageSize, string? search, string sortBy, bool descending, CancellationToken cancellationToken = default)
        {
            var query = _context.TeamMembers.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLowerInvariant();
                query = query.Where(t => t.Name.ToLower().Contains(term) || t.Email.ToLower().Contains(term));
            }
            var totalCount =  await query.CountAsync(cancellationToken);

            var sorted = (sortBy, descending) switch
            {
                ("name", false) => query.OrderBy(t => t.Name),
                ("name", true) => query.OrderByDescending(t => t.Name),
                (_, true) => query.OrderByDescending(t => t.Id),
                _ => query.OrderBy(t => t.Id)
            };
            var items = await sorted
                .ThenBy(t => t.Id)
                .Skip((int)Math.Min((long)(pageNumber - 1) * pageSize, totalCount))
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<TeamMember>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(
                    (double)totalCount / pageSize)
            };
        }

        public async Task<TeamMember?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.TeamMembers.FindAsync(new object[] { id }, cancellationToken);
        }

        public async Task<TeamMember> AddAsync(TeamMember teamMember, CancellationToken cancellationToken = default)
        {
            await _context.TeamMembers.AddAsync(teamMember, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return teamMember;
        }

        public async Task UpdateAsync(TeamMember teamMember, CancellationToken cancellationToken = default)
        {
            _context.TeamMembers.Update(teamMember);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var teamMember = await _context.TeamMembers.FindAsync(new object[] { id }, cancellationToken);

            if (teamMember == null)
                return false;

            _context.TeamMembers.Remove(teamMember);
            await _context.SaveChangesAsync(cancellationToken);

            return true;
        }
    }
}
