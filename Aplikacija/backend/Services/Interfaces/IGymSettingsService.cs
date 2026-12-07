using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Interfaces
{
    public interface IGymSettingsService
    {
        Task<GymSettingsResponseDto> GetAsync();
        Task<GymSettingsResponseDto> UpdateAsync(UpdateGymSettingsDto dto);
        Task<bool> IsWithinWorkingHoursAsync(DateTime startUtc, DateTime endUtc);
        Task<(string OpenTime, string CloseTime)> GetWorkingHoursAsync();
    }
}
