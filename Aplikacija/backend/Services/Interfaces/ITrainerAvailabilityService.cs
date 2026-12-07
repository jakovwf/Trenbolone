using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface ITrainerAvailabilityService
    {
        Task<IEnumerable<TrainerAvailabilityResponseDto>> GetAllAsync();
        Task<IEnumerable<TrainerAvailabilityResponseDto>> GetByTrainerIdAsync(int trainerProfileId);
        Task<TrainerAvailabilityResponseDto?> GetByIdAsync(int id);
        Task<TrainerAvailabilityResponseDto?> CreateAsync(CreateTrainerAvailabilityDto dto);
        Task<BulkTrainerAvailabilityResponseDto?> CreateBulkAsync(BulkCreateTrainerAvailabilityDto dto);
        Task<bool> DeleteAsync(int id);
    }
}
