using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface ITrainerProfileService
    {
        Task<IEnumerable<TrainerProfileResponseDto>> GetAllAsync();
        Task<TrainerProfileResponseDto?> GetByIdAsync(int id);
        Task<TrainerProfileResponseDto?> GetByUsernameAsync(string username);
        Task<TrainerProfileResponseDto?> GetByUserIdAsync(int userId);
        Task<TrainerProfileResponseDto?> CreateAsync(CreateTrainerProfileDto dto, IFormFile? image);
        Task<TrainerProfileResponseDto?> UpdateAsync(int id, UpdateTrainerProfileDto dto);
        Task<TrainerProfileResponseDto?> UpdateProfileImageAsync(int id, IFormFile image);
        Task<bool> IsTrainerActiveAsync(int id);
    }
}
