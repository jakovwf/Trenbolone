using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class TrainerProfileService : ITrainerProfileService
    {
        private readonly ProjContext _context;
        private readonly ICloudinaryService _cloudinaryService;

        public TrainerProfileService(ProjContext context, ICloudinaryService cloudinaryService)
        {
            _context           = context;
            _cloudinaryService = cloudinaryService;
        }

        public async Task<IEnumerable<TrainerProfileResponseDto>> GetAllAsync()
        {
            var profiles = await _context.TrainerProfiles
                .Include(p => p.user)
                .ToListAsync();

            return profiles.Select(MapToResponseDto);
        }

        public async Task<TrainerProfileResponseDto?> GetByIdAsync(int id)
        {
            var profile = await _context.TrainerProfiles
                .Include(p => p.user)
                .FirstOrDefaultAsync(p => p.ID == id);

            return profile is null ? null : MapToResponseDto(profile);
        }

        public async Task<TrainerProfileResponseDto?> GetByUsernameAsync(string username)
        {
            var normalizedUsername = username.Trim().ToLowerInvariant();
            var profile = await _context.TrainerProfiles
                .Include(p => p.user)
                .FirstOrDefaultAsync(p =>
                    p.user.normalized_username == normalizedUsername ||
                    p.user.username.ToLower() == normalizedUsername);

            return profile is null ? null : MapToResponseDto(profile);
        }

        public async Task<TrainerProfileResponseDto?> GetByUserIdAsync(int userId)
        {
            var profile = await _context.TrainerProfiles
                .Include(p => p.user)
                .FirstOrDefaultAsync(p => p.user_id == userId);

            return profile is null ? null : MapToResponseDto(profile);
        }

        public async Task<TrainerProfileResponseDto?> CreateAsync(CreateTrainerProfileDto dto, IFormFile? image)
        {
            string? imageUrl = null;

            var user = await _context.Users.FirstOrDefaultAsync(u => u.ID == dto.UserId && u.type == user_type.Trener);
            if (user is null)
                throw new KeyNotFoundException($"Trainer user with ID {dto.UserId} not found.");

            var alreadyExists = await _context.TrainerProfiles.AnyAsync(p => p.user_id == dto.UserId && !p.is_deleted);
            if (alreadyExists)
                throw new InvalidOperationException("Trainer profile already exists for this user.");

            if (image is not null)
                imageUrl = await _cloudinaryService.UploadImageAsync(image, "trainers");

            var profile = new TrainerProfiles
            {
                user_id         = dto.UserId,
                bio             = dto.Bio.Trim(),
                Specializations = dto.Specializations.Select(s => s.Trim()).Where(s => s.Length > 0).ToList(),
                Certifications  = dto.Certifications.Select(s => s.Trim()).Where(s => s.Length > 0).ToList(),
                profile_img_url = imageUrl,
                is_online       = false,
                is_deleted      = false
            };

            _context.TrainerProfiles.Add(profile);
            await _context.SaveChangesAsync();

            return await GetByIdAsync(profile.ID);
        }

        public async Task<TrainerProfileResponseDto?> UpdateAsync(int id, UpdateTrainerProfileDto dto)
        {
            var profile = await _context.TrainerProfiles
                .Include(p => p.user)
                .FirstOrDefaultAsync(p => p.ID == id);

            if (profile is null) return null;

            profile.bio = dto.Bio.Trim();
            profile.Specializations = dto.Specializations
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            profile.Certifications = dto.Certifications
                .Select(s => s.Trim())
                .Where(s => s.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            await _context.SaveChangesAsync();
            return MapToResponseDto(profile);
        }

        public async Task<TrainerProfileResponseDto?> UpdateProfileImageAsync(int id, IFormFile image)
        {
            var profile = await _context.TrainerProfiles
                .Include(p => p.user)
                .FirstOrDefaultAsync(p => p.ID == id);

            if (profile is null) return null;

            if (!string.IsNullOrWhiteSpace(profile.profile_img_url))
                await _cloudinaryService.DeleteImageAsync(profile.profile_img_url);

            profile.profile_img_url = await _cloudinaryService.UploadImageAsync(image, "trainers");

            await _context.SaveChangesAsync();

            return MapToResponseDto(profile);
        }

        public async Task<bool> IsTrainerActiveAsync(int id)
        {
            var profile = await _context.TrainerProfiles.FindAsync(id);
            return profile is not null && profile.is_online;
        }

        private static TrainerProfileResponseDto MapToResponseDto(TrainerProfiles profile)
        {
            return new TrainerProfileResponseDto
            {
                Id              = profile.ID,
                UserId          = profile.user_id,
                Username        = profile.user?.username,
                TrainerFullName = profile.user is not null
                    ? $"{profile.user.first_name} {profile.user.last_name}"
                    : "Nepoznat Trener",
                Bio             = profile.bio,
                IsOnline        = profile.is_online,
                ProfileImageUrl = profile.profile_img_url ?? profile.user?.profile_img_url,
                Specializations = profile.Specializations?.ToList() ?? [],
                Certifications  = profile.Certifications?.ToList()  ?? []
            };
        }
    }
}
