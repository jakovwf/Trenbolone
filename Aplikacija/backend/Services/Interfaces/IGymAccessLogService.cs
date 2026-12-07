using TrenboloneAPI.Services.Implementations.Interfaces;
using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface IGymAccessLogService
    {
        Task<IEnumerable<GymAccessLogResponseDto>>GetAllAsync();
        Task<GymAccessLogResponseDto?>GetByIdAsync(int id);
        Task<IEnumerable<GymAccessLogResponseDto>>GetByUserIdAsync(int id);

        Task<GymAccessLogResponseDto>CreateAsync(ScanGymAccessDto dto);
        Task<int> GetLiveCountAsync();
        Task<int[]> GetDailyStatsAsync(DateTime startDate, int days);
        Task<int[]> GetHourlyStatsAsync(DateTime date);
    }
}
