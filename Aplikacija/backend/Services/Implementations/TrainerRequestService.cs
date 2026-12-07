using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class TrainerRequestService : ITrainerRequestService
    {
        private readonly ProjContext _context;

        public TrainerRequestService(ProjContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<TrainerRequestResponseDto>> GetAllAsync()
        {
            var requests = await BaseQuery()
                .OrderBy(r => r.status == TrainerRequestStatus.Pending ? 0 : 1)
                .ThenByDescending(r => r.created_at)
                .ToListAsync();

            return requests.Select(MapToDto);
        }

        public async Task<TrainerRequestResponseDto?> GetLatestByUserIdAsync(int userId)
        {
            var request = await BaseQuery()
                .Where(r => r.userID == userId)
                .OrderByDescending(r => r.created_at)
                .FirstOrDefaultAsync();

            return request is null ? null : MapToDto(request);
        }

        public async Task<TrainerRequestResponseDto> CreateAsync(int userId, CreateTrainerRequestDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.ID == userId);
            if (user is null)
                throw new KeyNotFoundException("Korisnik nije pronadjen.");

            if (user.type == user_type.Trener)
                throw new InvalidOperationException("Korisnik je vec trener.");

            var hasPending = await _context.TrainerRequests.AnyAsync(r =>
                r.userID == userId && r.status == TrainerRequestStatus.Pending);

            if (hasPending)
                throw new InvalidOperationException("Vec postoji zahtev koji ceka odobrenje.");

            var request = new TrainerRequests
            {
                userID = userId,
                bio = dto.Bio.Trim(),
                Specializations = NormalizeList(dto.Specializations),
                Certifications = NormalizeList(dto.Certifications),
                message = string.IsNullOrWhiteSpace(dto.Message) ? null : dto.Message.Trim(),
                status = TrainerRequestStatus.Pending
            };

            _context.TrainerRequests.Add(request);
            await _context.SaveChangesAsync();

            return MapToDto((await BaseQuery().FirstAsync(r => r.ID == request.ID)));
        }

        public async Task<TrainerRequestResponseDto?> ApproveAsync(int id, int adminId, ReviewTrainerRequestDto dto)
        {
            var request = await BaseQuery().FirstOrDefaultAsync(r => r.ID == id);
            if (request is null) return null;

            if (request.status != TrainerRequestStatus.Pending)
                throw new InvalidOperationException("Zahtev je vec obradjen.");

            request.status = TrainerRequestStatus.Approved;
            request.admin_note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
            request.reviewed_byID = adminId;
            request.reviewed_at = DateTime.UtcNow;
            request.user.type = user_type.Trener;

            var hasProfile = await _context.TrainerProfiles.AnyAsync(p => p.user_id == request.userID);
            if (!hasProfile)
            {
                _context.TrainerProfiles.Add(new TrainerProfiles
                {
                    user_id = request.userID,
                    bio = request.bio,
                    Specializations = request.Specializations,
                    Certifications = request.Certifications,
                    profile_img_url = request.user.profile_img_url,
                    is_online = false,
                    is_deleted = false
                });
            }

            await _context.SaveChangesAsync();
            return MapToDto(request);
        }

        public async Task<TrainerRequestResponseDto?> RejectAsync(int id, int adminId, ReviewTrainerRequestDto dto)
        {
            var request = await BaseQuery().FirstOrDefaultAsync(r => r.ID == id);
            if (request is null) return null;

            if (request.status != TrainerRequestStatus.Pending)
                throw new InvalidOperationException("Zahtev je vec obradjen.");

            request.status = TrainerRequestStatus.Rejected;
            request.admin_note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
            request.reviewed_byID = adminId;
            request.reviewed_at = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return MapToDto(request);
        }

        private IQueryable<TrainerRequests> BaseQuery()
        {
            return _context.TrainerRequests
                .Include(r => r.user)
                .Include(r => r.reviewed_by);
        }

        private static List<string> NormalizeList(IEnumerable<string> values)
        {
            return values
                .Select(value => value.Trim())
                .Where(value => value.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static TrainerRequestResponseDto MapToDto(TrainerRequests request) => new()
        {
            Id = request.ID,
            UserId = request.userID,
            Username = request.user.username,
            UserFullName = $"{request.user.first_name} {request.user.last_name}",
            Email = request.user.email,
            PhoneNumber = request.user.phonenumber,
            Status = request.status.ToString(),
            Bio = request.bio,
            Specializations = request.Specializations?.ToList() ?? [],
            Certifications = request.Certifications?.ToList() ?? [],
            Message = request.message,
            AdminNote = request.admin_note,
            ReviewedById = request.reviewed_byID,
            ReviewedByFullName = request.reviewed_by is null
                ? null
                : $"{request.reviewed_by.first_name} {request.reviewed_by.last_name}",
            CreatedAt = request.created_at,
            ReviewedAt = request.reviewed_at
        };
    }
}
