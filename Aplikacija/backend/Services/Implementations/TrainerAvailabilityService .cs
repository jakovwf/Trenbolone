using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;
using TrenboloneAPI.Services.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class TrainerAvailabilityService : ITrainerAvailabilityService
    {
        private readonly ProjContext _context;
        private readonly IGymSettingsService _gymSettingsService;

        public TrainerAvailabilityService(ProjContext context)
            : this(context, new AlwaysOpenGymSettingsService())
        {
        }

        public TrainerAvailabilityService(ProjContext context, IGymSettingsService gymSettingsService)
        {
            _context = context;
            _gymSettingsService = gymSettingsService;
        }

        public async Task<IEnumerable<TrainerAvailabilityResponseDto>> GetAllAsync()
        {
            return await _context.TrainerAvailabilities
                .Include(a => a.trainerProfile)
                    .ThenInclude(p => p.user)
                .Where(a => !a.is_deleted)
                .Select(a => MapToDto(a))
                .ToListAsync();
        }

        public async Task<IEnumerable<TrainerAvailabilityResponseDto>> GetByTrainerIdAsync(int trainerProfileId)
        {
            return await _context.TrainerAvailabilities
                .Include(a => a.trainerProfile)
                    .ThenInclude(p => p.user)
                .Where(a => a.trainerProfileID == trainerProfileId && !a.is_deleted)
                .Select(a => MapToDto(a))
                .ToListAsync();
        }

        public async Task<TrainerAvailabilityResponseDto?> GetByIdAsync(int id)
        {
            var availability = await _context.TrainerAvailabilities
                .Include(a => a.trainerProfile)
                    .ThenInclude(p => p.user)
                .FirstOrDefaultAsync(a => a.ID == id && !a.is_deleted);

            return availability == null ? null : MapToDto(availability);
        }

        public async Task<TrainerAvailabilityResponseDto?> CreateAsync(CreateTrainerAvailabilityDto dto)
        {
            var start = dto.StartTime.ToUniversalTime();
            var end = dto.EndTime.ToUniversalTime();

            if (end <= start)
                throw new ArgumentException("EndTime must be after StartTime.");

            if (start <= DateTime.UtcNow)
                throw new ArgumentException("Availability cannot start in the past.");

            if (!await _gymSettingsService.IsWithinWorkingHoursAsync(start, end))
            {
                var workingHours = await _gymSettingsService.GetWorkingHoursAsync();
                throw new ArgumentException($"Termin mora biti u radnom vremenu teretane ({workingHours.OpenTime} - {workingHours.CloseTime}).");
            }

            var trainerExists = await _context.TrainerProfiles
                .AnyAsync(p => p.ID == dto.TrainerProfileId);

            if (!trainerExists) return null;

            var overlaps = await _context.TrainerAvailabilities.AnyAsync(a =>
                a.trainerProfileID == dto.TrainerProfileId &&
                !a.is_deleted &&
                a.start_time < end &&
                start < a.end_time);

            if (overlaps)
                throw new InvalidOperationException("Trainer already has an overlapping availability.");

            var availability = new TrainerAvailabilities
            {
                trainerProfileID = dto.TrainerProfileId,
                start_time       = start,
                end_time         = end,
                is_available     = true,
                is_deleted       = false
            };

            _context.TrainerAvailabilities.Add(availability);
            await _context.SaveChangesAsync();

            return await GetByIdAsync(availability.ID);
        }

        public async Task<BulkTrainerAvailabilityResponseDto?> CreateBulkAsync(BulkCreateTrainerAvailabilityDto dto)
        {
            if (dto.Slots.Count == 0)
                throw new ArgumentException("At least one availability slot is required.");

            if (dto.Slots.Count > 250)
                throw new ArgumentException("A maximum of 250 availability slots can be created at once.");

            var trainerProfile = await _context.TrainerProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ID == dto.TrainerProfileId);

            if (trainerProfile == null)
                return null;

            var gymSettings = await _gymSettingsService.GetAsync();
            var slots = dto.Slots
                .Select(slot => new
                {
                    Start = slot.StartTime.ToUniversalTime(),
                    End = slot.EndTime.ToUniversalTime()
                })
                .OrderBy(slot => slot.Start)
                .ThenBy(slot => slot.End)
                .ToList();

            var minStart = slots.Min(slot => slot.Start);
            var maxEnd = slots.Max(slot => slot.End);
            var existingSlots = await _context.TrainerAvailabilities
                .AsNoTracking()
                .Where(a =>
                    a.trainerProfileID == dto.TrainerProfileId &&
                    a.start_time < maxEnd &&
                    minStart < a.end_time)
                .Select(a => new { Start = a.start_time, End = a.end_time })
                .ToListAsync();

            var acceptedSlots = new List<(DateTime Start, DateTime End)>();
            var newAvailabilities = new List<TrainerAvailabilities>();
            var skippedCount = 0;

            foreach (var slot in slots)
            {
                var isValid =
                    slot.End > slot.Start &&
                    slot.Start > DateTime.UtcNow &&
                    IsWithinWorkingHours(slot.Start, slot.End, gymSettings);
                var overlapsExisting = existingSlots.Any(existing =>
                    existing.Start < slot.End && slot.Start < existing.End);
                var overlapsBatch = acceptedSlots.Any(accepted =>
                    accepted.Start < slot.End && slot.Start < accepted.End);

                if (!isValid || overlapsExisting || overlapsBatch)
                {
                    skippedCount++;
                    continue;
                }

                acceptedSlots.Add((slot.Start, slot.End));
                newAvailabilities.Add(new TrainerAvailabilities
                {
                    trainerProfileID = dto.TrainerProfileId,
                    start_time = slot.Start,
                    end_time = slot.End,
                    is_available = true,
                    is_deleted = false
                });
            }

            if (newAvailabilities.Count > 0)
            {
                _context.TrainerAvailabilities.AddRange(newAvailabilities);
                await _context.SaveChangesAsync();
            }

            return new BulkTrainerAvailabilityResponseDto
            {
                CreatedCount = newAvailabilities.Count,
                SkippedCount = skippedCount
            };
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var availability = await _context.TrainerAvailabilities.FindAsync(id);
            if (availability == null) return false;

            var hasActiveAppointment = await _context.TrainingAppointments.AnyAsync(a =>
                a.trainerAvailabilityID == id &&
                a.status != AppointmentStatus.Otkazano &&
                a.status != AppointmentStatus.Zavrseno);

            if (hasActiveAppointment)
                throw new InvalidOperationException("Availability has an active appointment and cannot be deleted.");

            availability.is_deleted = true;
            await _context.SaveChangesAsync();
            return true;
        }

        private static TrainerAvailabilityResponseDto MapToDto(TrainerAvailabilities a) => new()
        {
            Id              = a.ID,
            TrainerProfileId = a.trainerProfileID,
            TrainerFullName = a.trainerProfile?.user != null
                ? $"{a.trainerProfile.user.first_name} {a.trainerProfile.user.last_name}"
                : "Nepoznat trener",
            StartTime    = a.start_time,
            EndTime      = a.end_time,
            IsAvailable  = a.is_available
        };

        private static bool IsWithinWorkingHours(
            DateTime startUtc,
            DateTime endUtc,
            GymSettingsResponseDto settings)
        {
            var openTime = TimeOnly.Parse(settings.OpenTime);
            var closeTime = TimeOnly.Parse(settings.CloseTime);
            var timeZone = GetGymTimeZone();
            var localStart = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(startUtc, DateTimeKind.Utc), timeZone);
            var localEnd = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(endUtc, DateTimeKind.Utc), timeZone);

            if (localStart.Date != localEnd.Date)
                return false;

            var startTime = TimeOnly.FromDateTime(localStart);
            var endTime = TimeOnly.FromDateTime(localEnd);
            return startTime >= openTime && endTime <= closeTime;
        }

        private static TimeZoneInfo GetGymTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Europe/Belgrade");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
            }
            catch (InvalidTimeZoneException)
            {
                return TimeZoneInfo.Local;
            }
        }

        private sealed class AlwaysOpenGymSettingsService : IGymSettingsService
        {
            public Task<GymSettingsResponseDto> GetAsync() => Task.FromResult(new GymSettingsResponseDto
            {
                Id = 1,
                Name = "Test gym",
                OpenTime = "00:00",
                CloseTime = "23:59"
            });

            public Task<GymSettingsResponseDto> UpdateAsync(UpdateGymSettingsDto dto) => GetAsync();

            public Task<bool> IsWithinWorkingHoursAsync(DateTime startUtc, DateTime endUtc) => Task.FromResult(true);

            public Task<(string OpenTime, string CloseTime)> GetWorkingHoursAsync() => Task.FromResult(("00:00", "23:59"));
        }
    }
}
