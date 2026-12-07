using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Errors;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class FaultReportService : IFaultReportService
    {
        private readonly ProjContext _context;
        private readonly ICloudinaryService _cloudinaryService;

        public FaultReportService(ProjContext context, ICloudinaryService cloudinaryService)
        {
            _context = context;
            _cloudinaryService = cloudinaryService;
        }

        public async Task<IEnumerable<FaultReportsResponseDto>> GetAllAsync()
        {
            var reports = await _context.FaultReports
                .Include(f => f.reported_by)
                .OrderByDescending(f => f.reported_at)
                .ToListAsync();

            return reports.Select(MapToResponseDto);
        }

        public async Task<FaultReportsResponseDto?> GetByIdAsync(int id)
        {
            var report = await _context.FaultReports
                .Include(f => f.reported_by)
                .FirstOrDefaultAsync(f => f.ID == id);

            return report is null ? null : MapToResponseDto(report);
        }

        public async Task<IEnumerable<FaultReportsResponseDto>> GetByUserIdAsync(int userId)
        {
            var reports = await _context.FaultReports
                .Include(f => f.reported_by)
                .Where(f => f.reported_by != null && f.reported_by.ID == userId)
                .OrderByDescending(f => f.reported_at)
                .ToListAsync();

            return reports.Select(MapToResponseDto);
        }

        public async Task<FaultReportsResponseDto> CreateAsync(CreateFaultReportsDto dto, int userId, int createdByUserId, IFormFile? image)
        {
            var user = await _context.Users.FindAsync(userId);

            if (user is null)
                throw new KeyNotFoundException($"User with ID {userId} not found.");

            string? imageUrl = null;

            if (image is not null)
            {
                try
                {
                    imageUrl = await _cloudinaryService.UploadImageAsync(image, "faults");
                }
                catch (ArgumentException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException($"Greska pri uploadu slike: {ex.Message}");
                }
            }

            var report = new FaultReports
            {
                reported_by    = user,
                created_by_user_id = createdByUserId,
                fault_tittle   = dto.FaultTitle.Trim(),
                description    = dto.Description.Trim(),
                location       = dto.Location.Trim(),
                image_url      = imageUrl,
                fault_status   = FaultStatus.Pending,
                admin_notified = false,
                is_fixed       = false,
                reported_at    = DateTime.UtcNow,
                is_deleted     = false
            };

            _context.FaultReports.Add(report);
            await _context.SaveChangesAsync();

            return MapToResponseDto(report);
        }

        public async Task<FaultReportsResponseDto?> UpdateStatusAsync(int id, FaultStatus status, string? workerNote)
        {
            var report = await _context.FaultReports
                .Include(f => f.reported_by)
                .FirstOrDefaultAsync(f => f.ID == id);

            if (report is null)
                return null;

            if (!IsAllowedTransition(report.fault_status, status))
                throw new ConflictException("Fault report cannot move to the requested status.");

            report.fault_status = status;
            report.worker_note  = workerNote ?? report.worker_note;

            if (status == FaultStatus.Fixed)
            {
                report.is_fixed = true;
                report.fixed_at = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return MapToResponseDto(report);
        }

        public async Task<bool> DeleteAsync(int id, int deletedByUserId)
        {
            var report = await _context.FaultReports.FindAsync(id);

            if (report is null)
                return false;

            report.is_deleted = true;
            report.deleted_at = DateTime.UtcNow;
            report.deleted_by_user_id = deletedByUserId;
            await _context.SaveChangesAsync();

            return true;
        }

        private static bool IsAllowedTransition(FaultStatus current, FaultStatus next)
        {
            if (current == next)
                return true;

            return current switch
            {
                FaultStatus.Pending => next is FaultStatus.Under_Review or FaultStatus.Confirmed or FaultStatus.Rejected,
                FaultStatus.Under_Review => next is FaultStatus.Confirmed or FaultStatus.Rejected or FaultStatus.Fixed,
                FaultStatus.Confirmed => next is FaultStatus.Fixed or FaultStatus.Rejected,
                FaultStatus.Rejected => false,
                FaultStatus.Fixed => false,
                _ => false
            };
        }

        private static FaultReportsResponseDto MapToResponseDto(FaultReports report)
        {
            return new FaultReportsResponseDto
            {
                Id            = report.ID,
                UserId        = report.reported_by?.ID,
                UserName      = report.reported_by?.username,
                FaultTitle    = report.fault_tittle,
                Description   = report.description,
                Location      = report.location,
                ImageUrl      = report.image_url,
                FaultStatus   = report.fault_status,
                WorkerNote    = report.worker_note,
                AdminNotified = report.admin_notified,
                IsFixed       = report.is_fixed,
                ReportedAt    = report.reported_at,  
                FixedAt       = report.fixed_at
            };
        }
    }
}
