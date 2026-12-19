namespace TaskManagement.Business.Repositories.Interfaces;

public sealed record Account(string Id, string? UserName, string? Email, IList<string> Roles, int? TeamMemberId);

public interface IAccountRepository
{
    Task<IReadOnlyList<string>> CreateAsync(string email, string password, int teamMemberId, string role,
        CancellationToken cancellationToken);
    Task<Account?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken);
    Task<Account?> FindRefreshAccountAsync(string tokenHash, DateTime now, CancellationToken cancellationToken);
    Task SaveRefreshTokenAsync(string userId, string tokenHash, DateTime createdAt,
        DateTime expiresAt, CancellationToken cancellationToken);
    Task RevokeRefreshTokenAsync(string tokenHash, DateTime now, CancellationToken cancellationToken);
    Task<bool> RotateRefreshTokenAsync(string currentHash, string userId, string replacementHash,
        DateTime now, DateTime expiresAt, CancellationToken cancellationToken);
}
