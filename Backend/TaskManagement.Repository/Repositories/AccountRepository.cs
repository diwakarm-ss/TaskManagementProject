using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskManagement.Business.Repositories.Interfaces;
using TaskManagement.Repository.Data;
using TaskManagement.Repository.Models;

namespace TaskManagement.Repository.Repositories;

public class AccountRepository(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager) : IAccountRepository
{
    public async Task<IReadOnlyList<string>> CreateAsync(string email, string password, int teamMemberId,
        string role, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.TeamMembers.AnyAsync(member => member.Id == teamMemberId, cancellationToken))
            return ["The selected team member does not exist."];

        if (await context.Users.AnyAsync(user => user.TeamMemberId == teamMemberId, cancellationToken))
            return ["The selected team member already has an account."];

        var normalizedEmail = userManager.NormalizeEmail(email);
        if (await context.Users.AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken))
            return ["An account already uses this email address."];

        try
        {
            var user = new ApplicationUser { UserName = email, Email = email, TeamMemberId = teamMemberId };
            var created = await userManager.CreateAsync(user, password);
            if (!created.Succeeded)
                return created.Errors.Select(error => error.Description).ToArray();

            var assigned = await userManager.AddToRoleAsync(user, role);
            if (!assigned.Succeeded)
                return assigned.Errors.Select(error => error.Description).ToArray();

            await transaction.CommitAsync(cancellationToken);
            return [];
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return ["This email or team member is already linked to an account."];
        }
    }

    public async Task<Account?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || !await userManager.CheckPasswordAsync(user, password))
            return null;

        return await ToAccountAsync(user);
    }

    public async Task<Account?> FindRefreshAccountAsync(string tokenHash, DateTime now,
        CancellationToken cancellationToken)
    {
        var token = await ActiveRefreshToken(tokenHash, now)
            .AsNoTracking()
            .Include(token => token.User)
            .FirstOrDefaultAsync(cancellationToken);

        return token?.User is { } user ? await ToAccountAsync(user) : null;
    }

    public async Task SaveRefreshTokenAsync(string userId, string tokenHash, DateTime createdAt,
        DateTime expiresAt, CancellationToken cancellationToken)
    {
        AddRefreshToken(userId, tokenHash, createdAt, expiresAt);
        await context.SaveChangesAsync(cancellationToken);
    }

    public Task RevokeRefreshTokenAsync(string tokenHash, DateTime now, CancellationToken cancellationToken) =>
        ActiveRefreshToken(tokenHash, now).ExecuteUpdateAsync(
            setters => setters.SetProperty(token => token.RevokedAtUtc, now), cancellationToken);

    public async Task<bool> RotateRefreshTokenAsync(string currentHash, string userId, string replacementHash,
        DateTime now, DateTime expiresAt, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var revoked = await ActiveRefreshToken(currentHash, now)
            .Where(token => token.UserId == userId)
            .ExecuteUpdateAsync(update => update
                .SetProperty(token => token.RevokedAtUtc, now)
                .SetProperty(token => token.ReplacedByTokenHash, replacementHash), cancellationToken);

        if (revoked == 0)
            return false;

        await SaveRefreshTokenAsync(userId, replacementHash, now, expiresAt, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private IQueryable<RefreshToken> ActiveRefreshToken(string hash, DateTime now)
    {
        return context.RefreshTokens.Where(token =>
            token.TokenHash == hash && token.RevokedAtUtc == null && token.ExpiresAtUtc > now);
    }

    private void AddRefreshToken(string userId, string hash, DateTime createdAt, DateTime expiresAt)
    {
        context.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = hash,
            CreatedAtUtc = createdAt,
            ExpiresAtUtc = expiresAt
        });
    }

    private async Task<Account> ToAccountAsync(ApplicationUser user)
    {
        return new Account(user.Id, user.UserName, user.Email, await userManager.GetRolesAsync(user), user.TeamMemberId);
    }
}
