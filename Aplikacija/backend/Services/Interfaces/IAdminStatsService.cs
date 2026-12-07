using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface IAdminStatsService
    {
        Task<int> GetCurrentUsersAsync();
        Task<List<AdminStatsPointDto>> GetVisitStatsAsync(string period);
        Task<List<AdminStatsPointDto>> GetRevenueStatsAsync(string period);
        Task<AdminBusinessStatsDto> GetBusinessOverviewAsync(string period, int limit);
    }
}
