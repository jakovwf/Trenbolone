using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Errors;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class TrainingAppointmentService : ITrainingAppointmentService
    {
        private readonly ProjContext _context;
        private const int WeeklyAppointmentLimit = 3;

        public TrainingAppointmentService(ProjContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<TrainingAppointmentResponseDto>> GetAllAsync()
        {
            await CompleteExpiredAppointmentsAsync();

            return await _context.TrainingAppointments
                .Include(a => a.user)
                .Include(a => a.trainerAvailability)
                    .ThenInclude(ta => ta.trainerProfile)
                        .ThenInclude(tp => tp.user)
                .Select(a => MapToDto(a))
                .ToListAsync();
        }

        public async Task<IEnumerable<TrainingAppointmentResponseDto>> GetByUserIdAsync(int userId)
        {
            await CompleteExpiredAppointmentsAsync();

            return await _context.TrainingAppointments
                .Include(a => a.user)
                .Include(a => a.trainerAvailability)
                    .ThenInclude(ta => ta.trainerProfile)
                        .ThenInclude(tp => tp.user)
                .Where(a => a.userID == userId)
                .Select(a => MapToDto(a))
                .ToListAsync();
        }

        public async Task<PagedTrainingAppointmentsResponseDto> GetByUserIdPagedAsync(int userId, int page, int pageSize)
        {
            await CompleteExpiredAppointmentsAsync();

            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 5, 25);

            var query = _context.TrainingAppointments
                .AsNoTracking()
                .Where(a => a.userID == userId && a.status != AppointmentStatus.Otkazano);

            var totalCount = await query.CountAsync();
            var appointments = await query
                .Include(a => a.user)
                .Include(a => a.trainerAvailability)
                    .ThenInclude(ta => ta.trainerProfile)
                        .ThenInclude(tp => tp.user)
                .OrderByDescending(a => a.trainerAvailability.start_time)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedTrainingAppointmentsResponseDto
            {
                Items = appointments.Select(MapToDto).ToList(),
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                HasMore = page * pageSize < totalCount
            };
        }

        public async Task<IEnumerable<TrainingAppointmentResponseDto>> GetByTrainerIdAsync(int trainerProfileId)
        {
            await CompleteExpiredAppointmentsAsync();

            return await _context.TrainingAppointments
                .Include(a => a.user)
                .Include(a => a.trainerAvailability)
                    .ThenInclude(ta => ta.trainerProfile)
                        .ThenInclude(tp => tp.user)
                .Where(a => a.trainerAvailability.trainerProfileID == trainerProfileId)
                .Select(a => MapToDto(a))
                .ToListAsync();
        }

        public async Task<TrainingAppointmentResponseDto?> GetByIdAsync(int id)
        {
            await CompleteExpiredAppointmentsAsync();

            var appointment = await _context.TrainingAppointments
                .Include(a => a.user)
                .Include(a => a.trainerAvailability)
                    .ThenInclude(ta => ta.trainerProfile)
                        .ThenInclude(tp => tp.user)
                .FirstOrDefaultAsync(a => a.ID == id);

            return appointment == null ? null : MapToDto(appointment);
        }

        public async Task<TrainingAppointmentResponseDto?> BookAsync(CreateTrainingAppointmentDto dto)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var now = DateTime.UtcNow;
            var availability = await _context.TrainerAvailabilities
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.ID == dto.TrainerAvailabilityId && !a.is_deleted);

            if (availability == null || !availability.is_available || availability.start_time <= now)
                return null;

            var userExists = await _context.Users.AnyAsync(u => u.ID == dto.UserId && u.type == user_type.Korisnik);
            if (!userExists) return null;

            var hasValidMembership = await _context.UserMemberships
                .AnyAsync(um =>
                    um.user_id == dto.UserId &&
                    um.start_date <= availability.start_time &&
                    um.end_date >= availability.end_time &&
                    um.payment_status == "paid" &&
                    um.membership != null &&
                    um.membership.IsActive &&
                    !um.membership.IsDeleted);

            if (!hasValidMembership)
                throw new InvalidOperationException("Za zakazivanje termina potrebna je aktivna članarina koja važi do kraja izabranog treninga.");
            // Provera nedeljnog limita
            var weekStart = availability.start_time.Date.AddDays(-(int)availability.start_time.DayOfWeek + (int)DayOfWeek.Monday);
            if (availability.start_time.DayOfWeek == DayOfWeek.Sunday)
                weekStart = availability.start_time.Date.AddDays(-6);
            var weekEnd = weekStart.AddDays(7);

            var weeklyCount = await _context.TrainingAppointments
                .Include(a => a.trainerAvailability)
                .CountAsync(a =>
                    a.userID == dto.UserId &&
                    a.status != AppointmentStatus.Otkazano &&
                    a.trainerAvailability.start_time >= weekStart &&
                    a.trainerAvailability.start_time < weekEnd);

            if (weeklyCount >= WeeklyAppointmentLimit)
                throw new InvalidOperationException($"Za izabranu nedelju ste dostigli limit od {WeeklyAppointmentLimit} zakazana treninga. Izaberite termin u narednoj nedelji.");

            var updatedRows = await _context.Database.ExecuteSqlInterpolatedAsync($@"
                UPDATE ""TrainerAvailabilities""
                SET is_available = FALSE
                WHERE ""ID"" = {dto.TrainerAvailabilityId}
                  AND is_available = TRUE
                  AND is_deleted = FALSE
                  AND start_time > {now}");

            if (updatedRows == 0)
                throw new ConflictException("Appointment is no longer available.");

            var appointment = new TrainingAppointments
            {
                trainerAvailabilityID = dto.TrainerAvailabilityId,
                userID                = dto.UserId,
                status                = AppointmentStatus.Zakazano,
                created_at            = DateTime.UtcNow
            };

            try
            {
                _context.TrainingAppointments.Add(appointment);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex) when (DatabaseExceptionClassifier.IsConstraint(ex, "IX_TrainingAppointments_trainerAvailabilityID"))
            {
                throw new ConflictException("Appointment is no longer available.");
            }

            return await GetByIdAsync(appointment.ID);
        }

        public async Task<TrainingAppointmentResponseDto?> AcceptAsync(int id)
        {
            await CompleteExpiredAppointmentsAsync();

            var appointment = await _context.TrainingAppointments
                .FirstOrDefaultAsync(a => a.ID == id);

            if (appointment == null || appointment.status != AppointmentStatus.Zakazano)
                return null;

            appointment.status = AppointmentStatus.Prihvaceno;
            await _context.SaveChangesAsync();

            return await GetByIdAsync(id);
        }

        public async Task<TrainingAppointmentResponseDto?> CompleteAsync(int id)
        {
            await CompleteExpiredAppointmentsAsync();

            var appointment = await _context.TrainingAppointments
                .Include(a => a.trainerAvailability)
                .FirstOrDefaultAsync(a => a.ID == id);

            if (appointment == null || appointment.status == AppointmentStatus.Otkazano || appointment.status == AppointmentStatus.Zavrseno)
                return null;

            if (appointment.trainerAvailability.start_time > DateTime.UtcNow)
                throw new InvalidOperationException("Appointment cannot be completed before it starts.");

            appointment.status = AppointmentStatus.Zavrseno;
            await _context.SaveChangesAsync();

            return await GetByIdAsync(id);
        }

        public async Task<bool> CancelAsync(int id)
        {
            await CompleteExpiredAppointmentsAsync();

            var appointment = await _context.TrainingAppointments
                .Include(a => a.trainerAvailability)
                .FirstOrDefaultAsync(a => a.ID == id);

            if (appointment == null || appointment.status == AppointmentStatus.Otkazano || appointment.status == AppointmentStatus.Zavrseno)
                return false;

            var canReleaseAvailability =
                appointment.status is AppointmentStatus.Zakazano or AppointmentStatus.Prihvaceno &&
                appointment.trainerAvailability.start_time > DateTime.UtcNow;

            appointment.status       = AppointmentStatus.Otkazano;
            appointment.cancelled_at = DateTime.UtcNow;

            if (canReleaseAvailability)
                appointment.trainerAvailability.is_available = true;

            await _context.SaveChangesAsync();
            return true;
        }

        private async Task CompleteExpiredAppointmentsAsync()
        {
            var now = DateTime.UtcNow;

            var expiredAppointments = await _context.TrainingAppointments
                .Include(a => a.trainerAvailability)
                .Where(a =>
                    (a.status == AppointmentStatus.Zakazano || a.status == AppointmentStatus.Prihvaceno) &&
                    a.trainerAvailability.end_time <= now)
                .ToListAsync();

            if (expiredAppointments.Count == 0)
                return;

            foreach (var appointment in expiredAppointments)
                appointment.status = AppointmentStatus.Zavrseno;

            await _context.SaveChangesAsync();
        }

        private static TrainingAppointmentResponseDto MapToDto(TrainingAppointments a) => new()
        {
            Id                    = a.ID,
            TrainerAvailabilityId = a.trainerAvailabilityID,
            UserId                = a.userID,
            TrainerUserId         = a.trainerAvailability?.trainerProfile?.user_id ?? 0,
            UserFullName          = a.user != null
                ? $"{a.user.first_name} {a.user.last_name}"
                : "Nepoznat korisnik",
            TrainerFullName = a.trainerAvailability?.trainerProfile?.user != null
                ? $"{a.trainerAvailability.trainerProfile.user.first_name} {a.trainerAvailability.trainerProfile.user.last_name}"
                : "Nepoznat trener",
            StartTime    = a.trainerAvailability?.start_time ?? DateTime.MinValue,
            EndTime      = a.trainerAvailability?.end_time ?? DateTime.MinValue,
            Status       = a.status.ToString(),
            CreatedAt    = a.created_at,
            CancelledAt  = a.cancelled_at
        };
    }
}
