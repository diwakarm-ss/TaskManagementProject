using TaskManagement.Shared.DTOs.Auth;

namespace TaskManagement.Business.Services.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponseDto?> RefreshAsync(RefreshTokenRequestDto dto, CancellationToken cancellationToken = default);

        Task LogoutAsync(RefreshTokenRequestDto dto, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<string>> RegisterAsync(RegisterRequestDto dto, CancellationToken cancellationToken = default);

        Task<LoginResponseDto?> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default);
    }
}
