using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using TaskManagement.Business.Repositories.Interfaces;
using TaskManagement.Business.Services.Interfaces;
using TaskManagement.Shared.DTOs.Auth;

namespace TaskManagement.Business.Services;

public class AuthService(IAccountRepository accounts, IAccessTokenIssuer accessTokenIssuer) : IAuthService
{
    public async Task<IReadOnlyList<string>> RegisterAsync(RegisterRequestDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.Role is not ("Member" or "ProjectManager"))
            return ["Choose Member or ProjectManager."];

        return await accounts.CreateAsync(dto.Email, dto.Password, dto.TeamMemberId, dto.Role, cancellationToken);
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default)
    {
        var account = await accounts.AuthenticateAsync(dto.Email, dto.Password, cancellationToken);
        if (account is null)
            return null;

        var response = CreateLoginResponse(account);
        var now = DateTime.UtcNow;
        await accounts.SaveRefreshTokenAsync(account.Id, HashRefreshToken(response.RefreshToken), now,
            now.AddDays(7), cancellationToken);
        return response;
    }

    public async Task<LoginResponseDto?> RefreshAsync(RefreshTokenRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        var currentHash = HashRefreshToken(dto.RefreshToken);
        var now = DateTime.UtcNow;
        var account = await accounts.FindRefreshAccountAsync(currentHash, now, cancellationToken);
        if (account is null)
            return null;

        var response = CreateLoginResponse(account);
        var rotated = await accounts.RotateRefreshTokenAsync(currentHash, account.Id,
            HashRefreshToken(response.RefreshToken), now, now.AddDays(7), cancellationToken);
        return rotated ? response : null;
    }

    public Task LogoutAsync(RefreshTokenRequestDto dto, CancellationToken cancellationToken = default) =>
        accounts.RevokeRefreshTokenAsync(HashRefreshToken(dto.RefreshToken), DateTime.UtcNow, cancellationToken);

    private LoginResponseDto CreateLoginResponse(Account account)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.Id),
            new(ClaimTypes.Name, account.UserName ?? string.Empty),
            new(ClaimTypes.Email, account.Email ?? string.Empty)
        };
        if (account.TeamMemberId is int teamMemberId)
            claims.Add(new Claim("teamMemberId", teamMemberId.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        claims.AddRange(account.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var expiresAt = DateTime.UtcNow.AddHours(1);
        return new LoginResponseDto
        {
            Token = accessTokenIssuer.Issue(claims, expiresAt),
            ExpiresAtUtc = expiresAt,
            RefreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
        };
    }

    private static string HashRefreshToken(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
