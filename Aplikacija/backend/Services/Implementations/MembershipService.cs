using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class MembershipService : IMembershipService
    {
        private readonly ProjContext _context;

        public MembershipService(ProjContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<MembershipResponseDto>> GetAllAsync()
        {
            var memberships = await _context.Memberships
                .OrderBy(m => m.Price)
                .ToListAsync();

            return memberships.Select(MapToResponseDto);
        }

        public async Task<MembershipResponseDto?> GetByIdAsync(int id)
        {
            var membership = await _context.Memberships
                .FirstOrDefaultAsync(m => m.Id == id);

            return membership is null ? null : MapToResponseDto(membership);
        }

        public async Task<MembershipResponseDto> CreateAsync(CreateMembershipDto dto)
        {
            var membership = new Membership
            {
                Name        = dto.Name,
                DurationDays = dto.DurationDays,
                Price       = dto.Price,
                Description = dto.Description,
                IsActive    = dto.IsActive,
                IsDeleted   = false
            };

            _context.Memberships.Add(membership);
            await _context.SaveChangesAsync();

            return MapToResponseDto(membership);
        }

        public async Task<MembershipResponseDto?> UpdateAsync(int id, CreateMembershipDto dto)
        {
            var membership = await _context.Memberships
                .FirstOrDefaultAsync(m => m.Id == id);

            if (membership is null)
                return null;

            membership.Name         = dto.Name;
            membership.DurationDays = dto.DurationDays;
            membership.Price        = dto.Price;
            membership.Description  = dto.Description;
            membership.IsActive     = dto.IsActive;

            await _context.SaveChangesAsync();

            return MapToResponseDto(membership);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var membership = await _context.Memberships
                .FirstOrDefaultAsync(m => m.Id == id);

            if (membership is null)
                return false;

            membership.IsDeleted = true;
            membership.IsActive  = false;

            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<MembershipResponseDto?> ToggleActiveAsync(int id)
        {
            var membership = await _context.Memberships
                .FirstOrDefaultAsync(m => m.Id == id);

            if (membership is null)
                return null;

            membership.IsActive = !membership.IsActive;
            await _context.SaveChangesAsync();

            return MapToResponseDto(membership);
        }

        private static MembershipResponseDto MapToResponseDto(Membership membership)
        {
            return new MembershipResponseDto
            {
                Id          = membership.Id,
                Name        = membership.Name,
                DurationDays = membership.DurationDays,
                Price       = membership.Price,
                Description = membership.Description,
                IsActive    = membership.IsActive
            };
        }
    }
}
