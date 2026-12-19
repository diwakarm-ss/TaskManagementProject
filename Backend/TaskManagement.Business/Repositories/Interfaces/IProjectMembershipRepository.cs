namespace TaskManagement.Business.Repositories.Interfaces;

public interface IProjectMembershipRepository
{
    Task<bool> HasRoleAsync(int projectId, string userId, string role, CancellationToken cancellationToken);
}
