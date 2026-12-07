using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Interfaces
{
    public interface IUserService
    {
        Task<IEnumerable<UserResponseDto>> GetAllUsersAsync();
        Task<UserResponseDto?> GetUsersByIdAsync(int id);
        Task<bool> UpdateUserAsync(int id, CreateUserDto updateDto);
        Task<UserResponseDto?> UpdateWorkerAsync(int id, UpdateWorkerDto updateDto);
        Task<UserResponseDto?> UpdateProfileImageAsync(int id, IFormFile image);
        Task<UserResponseDto?> RegenerateQrCodeAsync(int id);
        Task<bool> ChangePasswordAsync(int id, string currentPassword, string newPassword);
        Task<bool> SoftDeleteUserAsync(int id, string confirmation);
        Task<PagedOrdersResponseDto> GetOrdersByUserIdAsync(int userId, int page, int pageSize);
    }
}
