using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class GymSettingsService : IGymSettingsService
    {
        private const int SettingsId = 1;
        private readonly ProjContext _context;

        public GymSettingsService(ProjContext context)
        {
            _context = context;
        }

        public async Task<GymSettingsResponseDto> GetAsync()
        {
            var settings = await GetOrCreateSettingsAsync();
            return MapToDto(settings);
        }

        public async Task<GymSettingsResponseDto> UpdateAsync(UpdateGymSettingsDto dto)
        {
            var settings = await GetOrCreateSettingsAsync();

            settings.Name = dto.Name.Trim();
            settings.Description = dto.Description.Trim();
            settings.Address = dto.Address.Trim();
            settings.City = dto.City.Trim();
            settings.Phone = dto.Phone.Trim();
            settings.Email = dto.Email.Trim();
            settings.OpenTime = dto.OpenTime.Trim();
            settings.CloseTime = dto.CloseTime.Trim();
            settings.MapEmbedUrl = dto.MapEmbedUrl.Trim();
            settings.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return MapToDto(settings);
        }

        public async Task<bool> IsWithinWorkingHoursAsync(DateTime startUtc, DateTime endUtc)
        {
            var settings = await GetOrCreateSettingsAsync();
            var openTime = TimeOnly.Parse(settings.OpenTime);
            var closeTime = TimeOnly.Parse(settings.CloseTime);
            var timeZone = GetGymTimeZone();
            var localStart = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(startUtc, DateTimeKind.Utc), timeZone);
            var localEnd = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(endUtc, DateTimeKind.Utc), timeZone);

            if (localStart.Date != localEnd.Date)
                return false;

            var startTime = TimeOnly.FromDateTime(localStart);
            var endTime = TimeOnly.FromDateTime(localEnd);

            return startTime >= openTime && endTime <= closeTime;
        }

        public async Task<(string OpenTime, string CloseTime)> GetWorkingHoursAsync()
        {
            var settings = await GetOrCreateSettingsAsync();
            return (settings.OpenTime, settings.CloseTime);
        }

        private async Task<GymSettings> GetOrCreateSettingsAsync()
        {
            var settings = await _context.GymSettings.FirstOrDefaultAsync(s => s.Id == SettingsId);
            if (settings is not null)
                return settings;

            settings = new GymSettings
            {
                Id = SettingsId,
                Name = "Trenbolone Gym",
                Description = "Ozbiljna oprema, online clanarine i personalni treninzi na jednom mestu.",
                Address = "Aleksandra Medvedeva 4",
                City = "Nis 18000",
                Phone = "+381 061 111 1111",
                Email = "info@trenbolone.rs",
                OpenTime = "06:00",
                CloseTime = "23:00",
                MapEmbedUrl = "https://www.openstreetmap.org/export/embed.html?bbox=21.889657974243164%2C43.330067339313366%2C21.894679069519047%2C43.332720740708204&layer=mapnik&marker=43.33139405450129%2C21.892168521881104",
                UpdatedAt = DateTime.UtcNow
            };

            _context.GymSettings.Add(settings);
            await _context.SaveChangesAsync();
            return settings;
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

        private static GymSettingsResponseDto MapToDto(GymSettings settings) => new()
        {
            Id = settings.Id,
            Name = settings.Name,
            Description = settings.Description,
            Address = settings.Address,
            City = settings.City,
            Phone = settings.Phone,
            Email = settings.Email,
            OpenTime = settings.OpenTime,
            CloseTime = settings.CloseTime,
            MapEmbedUrl = settings.MapEmbedUrl,
            UpdatedAt = settings.UpdatedAt
        };
    }
}
