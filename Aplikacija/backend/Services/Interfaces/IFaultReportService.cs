using TrenboloneAPI.Services.Implementations.Interfaces;
using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface IFaultReportService
    {
        Task<IEnumerable<FaultReportsResponseDto>>GetAllAsync();
        Task<FaultReportsResponseDto?>GetByIdAsync(int id);
        Task<IEnumerable<FaultReportsResponseDto>>GetByUserIdAsync(int userId);
        Task<FaultReportsResponseDto>CreateAsync(CreateFaultReportsDto dto, int userId, int createdByUserId, IFormFile? image);

        Task<FaultReportsResponseDto?>UpdateStatusAsync(int id, FaultStatus status, string? workerNote);

        Task<bool>DeleteAsync(int id, int deletedByUserId);

    }
}
