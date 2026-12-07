using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Interfaces
{
    public interface ITrainerRequestService
    {
        Task<IEnumerable<TrainerRequestResponseDto>> GetAllAsync();
        Task<TrainerRequestResponseDto?> GetLatestByUserIdAsync(int userId);
        Task<TrainerRequestResponseDto> CreateAsync(int userId, CreateTrainerRequestDto dto);
        Task<TrainerRequestResponseDto?> ApproveAsync(int id, int adminId, ReviewTrainerRequestDto dto);
        Task<TrainerRequestResponseDto?> RejectAsync(int id, int adminId, ReviewTrainerRequestDto dto);
    }
}
