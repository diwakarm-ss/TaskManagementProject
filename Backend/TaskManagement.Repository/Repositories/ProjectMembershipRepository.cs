using Microsoft.EntityFrameworkCore;
using TaskManagement.Business.Repositories.Interfaces;
using TaskManagement.Repository.Data;

namespace TaskManagement.Repository.Repositories;

public class ProjectMembershipRepository(ApplicationDbContext context) : IProjectMembershipRepository
{
    public Task<bool> HasRoleAsync(int projectId, string userId, string role, CancellationToken cancellationToken)
    {
        return context.ProjectMemberships.AnyAsync(
            membership => membership.ProjectId == projectId &&
                          membership.UserId == userId &&
                          membership.Role == role,
            cancellationToken);
    }
}
