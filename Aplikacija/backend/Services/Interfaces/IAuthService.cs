using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponseDto?>RegisterAsync(CreateUserDto userDto);
        Task<AuthResponseDto?>LoginAsync(LoginDto loginDto);
         Task<AuthResponseDto?> RefreshAsync(string refreshToken);
        Task<bool> LogoutAsync(string refreshToken);
        Task<AuthResponseDto?> RegisterWorkerAsync(CreateWorkerDto workerDto);
    }
}