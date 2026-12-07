using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Errors;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class GymAccessLogService : IGymAccessLogService
    {
        private readonly ProjContext _context;

        public GymAccessLogService(ProjContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<GymAccessLogResponseDto>> GetAllAsync()
        {
            var logs = await _context.GymAccessLogs
                .Include(g => g.user)
                .OrderByDescending(g => g.scanned_at)
                .ToListAsync();

            return logs.Select(MapToResponseDto);
        }

        public async Task<GymAccessLogResponseDto?> GetByIdAsync(int id)
        {
            var log = await _context.GymAccessLogs
                .Include(g => g.user)
                .FirstOrDefaultAsync(g => g.ID == id);

            return log is null ? null : MapToResponseDto(log);
        }

        public async Task<IEnumerable<GymAccessLogResponseDto>> GetByUserIdAsync(int userId)
        {
            var logs = await _context.GymAccessLogs
                .Include(g => g.user)
                .Where(g => g.user.ID == userId)
                .OrderByDescending(g => g.scanned_at)
                .ToListAsync();

            return logs.Select(MapToResponseDto);
        }

       public async Task<GymAccessLogResponseDto> CreateAsync(ScanGymAccessDto dto)
        {
            var now = DateTime.UtcNow;
            var qrCode = dto.userQrCode?.Trim();

            if (string.IsNullOrWhiteSpace(qrCode))
                throw new ArgumentException("QR code token is required.");

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var user = await _context.Users.Where(p=>p.qr_code_token==qrCode).FirstOrDefaultAsync();

            if (user is null)
                throw new KeyNotFoundException("User with provided QR code was not found.");

            await _context.Database.ExecuteSqlInterpolatedAsync($@"SELECT pg_advisory_xact_lock({user.ID})");

            var hasMembership = user.type is user_type.Admin or user_type.Trener or user_type.Radnik
                || await _context.UserMemberships.AnyAsync(um =>
                    um.user_id == user.ID &&
                    um.start_date <= now &&
                    um.end_date >= now &&
                    um.payment_status == "paid" &&
                    um.membership != null &&
                    um.membership.IsActive &&
                    !um.membership.IsDeleted);
                

            if (!hasMembership)
            {
                var deniedLog = new GymAccessLogs
                {
                    user           = user,
                    access_granted = false,
                    denial_reason  = "Membership expired or not found.",
                    scanned_at     = now
                };

                _context.GymAccessLogs.Add(deniedLog);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return MapToResponseDto(deniedLog);
            }

            var openLog = await _context.GymAccessLogs
                .Include(g => g.user)
                .Where(g => g.user.qr_code_token == qrCode
                        && g.access_granted == true
                        && g.exited_at == null)
                .OrderByDescending(g => g.scanned_at)
                .FirstOrDefaultAsync();

            if (openLog is not null)
            {
                openLog.exited_at = now;
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return MapToResponseDto(openLog);
            }

            var log = new GymAccessLogs
            {
                user           = user,
                access_granted = true,
                denial_reason  = null,
                scanned_at     = now
            };

            try
            {
                _context.GymAccessLogs.Add(log);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex) when (DatabaseExceptionClassifier.IsConstraint(ex, "IX_GymAccessLogs_userID"))
            {
                throw new ConflictException("User already has an open gym access log.");
            }

            return MapToResponseDto(log);
        }

   
        public async Task<int> GetLiveCountAsync()
        {
            var usersCurrentlyInside = await _context.GymAccessLogs
                .Include(g => g.user)
                .Where(g => g.access_granted == true && g.exited_at == null)
                .Select(g => g.user.ID)
                .Distinct()
                .CountAsync();

            return usersCurrentlyInside;
        }

        public async Task<int[]> GetDailyStatsAsync(DateTime startDate, int days)
        {
            // Front šalje lokalni ISO bez 'Z' → Kind=Unspecified → Npgsql puca.
            // SpecifyKind kaže Npgsql-u: "tretiraj ovo kao UTC" bez konverzije vrednosti.
            var start = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc);
            var end   = DateTime.SpecifyKind(start.AddDays(days), DateTimeKind.Utc);

            var logs = await _context.GymAccessLogs
                .Include(g => g.user)
                .Where(g => g.access_granted
                        && g.scanned_at >= start
                        && g.scanned_at <  end)
                .ToListAsync();

            var result = new int[days];

            for (int i = 0; i < days; i++)
            {
                var dayStart = start.AddDays(i);
                var dayEnd   = dayStart.AddDays(1);

                result[i] = logs
                    .Where(g => g.scanned_at >= dayStart && g.scanned_at < dayEnd)
                    .Select(g => g.user.ID)
                    .Distinct()
                    .Count();
            }

            return result;
        }

        public async Task<int[]> GetHourlyStatsAsync(DateTime date)
        {
            var start = DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
            var end   = start.AddDays(1);

            var logs = await _context.GymAccessLogs
                .Where(x => x.access_granted
                        && x.scanned_at >= start
                        && x.scanned_at <  end)
                .ToListAsync();

            var result = new int[24];

            for (int hour = 0; hour < 24; hour++)
            {
                result[hour] = logs
                    .Where(x => x.scanned_at.Hour == hour)
                    .Count();
            }

            return result;
        }

        private static GymAccessLogResponseDto MapToResponseDto(GymAccessLogs log)
        {
            return new GymAccessLogResponseDto
            {
                Id            = log.ID,
                UserId        = log.user.ID,
                UserName      = log.user.username,
                ScannedAt     = log.scanned_at,
                AccessGranted = log.access_granted,
                DenialReason  = log.denial_reason,
                ExitedAt      = log.exited_at
            };
        }
    }
}
