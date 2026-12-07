using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Errors;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Services
{
    public class UserMembershipService : IUserMembershipService
    {
        private readonly ProjContext _context;

        public UserMembershipService(ProjContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<UserMembershipResponseDto>> GetAllAsync()
        {
            var memberships = await _context.UserMemberships
                .Include(um => um.user)
                .Include(um => um.membership)
                .ToListAsync();

            return memberships.Select(MapToResponseDto);
        }

        public async Task<UserMembershipResponseDto?> GetByIdAsync(int id)
        {
            var membership = await _context.UserMemberships
                .Include(um => um.user)
                .Include(um => um.membership)
                .FirstOrDefaultAsync(um => um.ID == id);

            return membership is null ? null : MapToResponseDto(membership);
        }

        public async Task<UserMembershipResponseDto?> GetActiveByUseridAsync(int userId)
        {
            var now = DateTime.UtcNow;

            var paidMemberships = await _context.UserMemberships
                .Include(um => um.user)
                .Include(um => um.membership)
                .Where(um =>
                    um.user_id == userId &&
                    um.end_date >= now &&
                    um.payment_status == "paid" &&
                    um.membership != null &&
                    um.membership.IsActive &&
                    !um.membership.IsDeleted)
                .OrderBy(um => um.start_date)
                .ToListAsync();

            var membership = paidMemberships.FirstOrDefault(um => um.start_date <= now);

            if (membership is null)
                return null;

            var response = MapToResponseDto(membership);
            response.EndDate = paidMemberships.Max(um => um.end_date);
            return response;
        }

        public async Task<UserMembershipResponseDto> CreateAsync(CreateUserMembershipDto dto)
        {
            var userExists = await _context.Users.AnyAsync(u => u.ID == dto.UserId);
            if (!userExists)
                throw new KeyNotFoundException($"User with ID {dto.UserId} not found.");

            var membership = await _context.Memberships
                .FirstOrDefaultAsync(m => m.Id == dto.MembershipId && m.IsActive && !m.IsDeleted);

            if (membership is null)
                throw new KeyNotFoundException($"Active membership with ID {dto.MembershipId} not found.");

            var paymentStatus = dto.PaymentStatus.Trim().ToLowerInvariant();
            if (paymentStatus is not ("paid" or "pending" or "failed"))
                throw new ArgumentException("PaymentStatus must be paid, pending or failed.");

            var now = DateTime.UtcNow;
            await using var transaction = await _context.Database.BeginTransactionAsync();
            if (_context.Database.IsRelational())
            {
                await _context.Database.ExecuteSqlInterpolatedAsync($@"SELECT pg_advisory_xact_lock({dto.UserId})");
            }

            var startDate = paymentStatus == "paid"
                ? await GetMembershipExtensionStartAsync(dto.UserId, now)
                : now;
            var endDate = startDate.AddDays(membership.DurationDays);

            var userMembership = new UserMemberships
            {
                user_id        = dto.UserId,
                membership_id  = dto.MembershipId,
                start_date     = startDate,
                end_date       = endDate,
                payment_method = dto.PaymentMethod.Trim(),
                payment_status = paymentStatus
            };

            _context.UserMemberships.Add(userMembership);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await _context.Entry(userMembership).Reference(um => um.user).LoadAsync();
            await _context.Entry(userMembership).Reference(um => um.membership).LoadAsync();

            return MapToResponseDto(userMembership);
        }

        private async Task<DateTime> GetMembershipExtensionStartAsync(int userId, DateTime now)
        {
            return await _context.UserMemberships
                .Where(um =>
                    um.user_id == userId &&
                    um.payment_status == "paid" &&
                    um.end_date > now)
                .OrderByDescending(um => um.end_date)
                .Select(um => (DateTime?)um.end_date)
                .FirstOrDefaultAsync() ?? now;
        }

        public async Task<bool> IsMembershipValidAsync(int userId)
        {
            var now = DateTime.UtcNow;

            return await _context.UserMemberships
                .AnyAsync(um =>
                    um.user_id == userId &&
                    um.start_date <= now &&
                    um.end_date >= now &&
                    um.payment_status == "paid" &&
                    um.membership != null &&
                    um.membership.IsActive &&
                    !um.membership.IsDeleted);
            }

        private static UserMembershipResponseDto MapToResponseDto(UserMemberships um)
        {
            return new UserMembershipResponseDto
            {
                Id             = um.ID,
                UserId         = um.user_id,
                UserName       = um.user?.username,   
                MembershipId   = um.membership_id,
                MembershipName = um.membership?.Name, 
                StartDate      = um.start_date,
                EndDate        = um.end_date,
                PaymentMethod  = um.payment_method,
                PaymentStatus  = um.payment_status
            };
        }
    }
}
