using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Interfaces;
using TrenboloneAPI.Validation;

namespace TrenboloneAPI.Services
{
    public class UserService : IUserService
    {
        private readonly ProjContext _context;
        private readonly ICloudinaryService _cloudinaryService;

        public UserService(ProjContext context, ICloudinaryService cloudinaryService)
        {
            _context           = context;
            _cloudinaryService = cloudinaryService;
        }

        public async Task<IEnumerable<UserResponseDto>> GetAllUsersAsync()
        {
            var users = await _context.Users
                .Include(u => u.user_memberships!)
                    .ThenInclude(um => um.membership)
                .ToListAsync();
            return users.Select(MapToResponseDto);
        }

        public async Task<UserResponseDto?> GetUsersByIdAsync(int id)
        {
            var user = await _context.Users
                .Include(u => u.user_memberships!)
                    .ThenInclude(um => um.membership)
                .FirstOrDefaultAsync(u => u.ID == id);
            return user is null ? null : MapToResponseDto(user);
        }

        public async Task<bool> UpdateUserAsync(int id, CreateUserDto updateDto)
        {
            var user = await _context.Users.FindAsync(id);
            if (user is null) return false;

            var address = UserInputNormalizer.NormalizeAddress(updateDto.adresa);
            var phoneNumber = UserInputNormalizer.NormalizePhoneNumber(updateDto.phonenumber);

            user.first_name  = updateDto.first_name.Trim();
            user.last_name   = updateDto.last_name.Trim();
            user.phonenumber = phoneNumber;
            user.adresa      = address;
            user.updated_at  = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<UserResponseDto?> UpdateWorkerAsync(int id, UpdateWorkerDto updateDto)
        {
            var worker = await _context.Users.FirstOrDefaultAsync(user => user.ID == id);
            if (worker is null || worker.type != user_type.Radnik)
                return null;

            var username = updateDto.Username.Trim().ToLowerInvariant();
            var email = updateDto.Email.Trim().ToLowerInvariant();

            var identityAlreadyUsed = await _context.Users.AnyAsync(user =>
                user.ID != id &&
                (user.normalized_username == username || user.normalized_email == email));

            if (identityAlreadyUsed)
                throw new InvalidOperationException("Korisnik sa tim emailom ili korisničkim imenom već postoji.");

            worker.username = username;
            worker.normalized_username = username;
            worker.email = email;
            worker.normalized_email = email;
            worker.first_name = updateDto.FirstName.Trim();
            worker.last_name = updateDto.LastName.Trim();
            worker.phonenumber = UserInputNormalizer.NormalizePhoneNumber(updateDto.PhoneNumber);
            worker.adresa = UserInputNormalizer.NormalizeAddress(updateDto.Address);
            worker.updated_at = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(updateDto.NewPassword))
            {
                worker.password = BCrypt.Net.BCrypt.HashPassword(updateDto.NewPassword);

                var activeRefreshTokens = await _context.RefreshTokens
                    .Where(token => token.UserId == id && !token.IsRevoked)
                    .ToListAsync();
                activeRefreshTokens.ForEach(token => token.IsRevoked = true);
            }

            await _context.SaveChangesAsync();
            return await GetUsersByIdAsync(id);
        }

        public async Task<UserResponseDto?> UpdateProfileImageAsync(int id, IFormFile image)
        {
            var user = await _context.Users.FindAsync(id);
            if (user is null) return null;

            if (!string.IsNullOrWhiteSpace(user.profile_img_url))
                await _cloudinaryService.DeleteImageAsync(user.profile_img_url);

            user.profile_img_url = await _cloudinaryService.UploadImageAsync(image, "users");
            user.updated_at      = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await GetUsersByIdAsync(id);
        }

        public async Task<UserResponseDto?> RegenerateQrCodeAsync(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user is null) return null;

            user.qr_code_token = Guid.NewGuid().ToString();
            user.updated_at = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return await GetUsersByIdAsync(id);
        }

        public async Task<bool> ChangePasswordAsync(int id, string currentPassword, string newPassword)
        {
            var user = await _context.Users.FindAsync(id);
            if (user is null || !BCrypt.Net.BCrypt.Verify(currentPassword, user.password))
                return false;

            user.password = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.updated_at = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SoftDeleteUserAsync(int id, string confirmation)
        {
            var user = await _context.Users.FindAsync(id);
            if (user is null) return false;

            var expectedConfirmation = $"{user.username}-obrisi";
            if (!string.Equals(confirmation?.Trim(), expectedConfirmation, StringComparison.Ordinal))
                return false;

            user.is_deleted = true;
            user.updated_at  = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        private static UserResponseDto MapToResponseDto(User user) => new()
        {
            Id              = user.ID,
            username        = user.username,
            email           = user.email,
            first_name      = user.first_name,
            last_name       = user.last_name,
            phonenumber     = user.phonenumber,
            adresa          = user.adresa ?? string.Empty,
            profile_img_url = user.profile_img_url,
            qr_code_token   = user.qr_code_token,
            type            = user.type.ToString(),
            is_active       = user.is_active,
            created_at      = user.created_at,
            userMembership  = MapActiveMembershipPeriod(user)
        };

        private static UserMembershipDto? MapActiveMembershipPeriod(User user)
        {
            var now = DateTime.UtcNow;
            var paidMemberships = user.user_memberships?
                .Where(um => um.payment_status == "paid" && um.end_date >= now)
                .OrderBy(um => um.start_date)
                .ToList();

            if (paidMemberships is null || paidMemberships.Count == 0)
                return null;

            var activeMembership = paidMemberships
                .Where(um => um.start_date <= now)
                .OrderBy(um => um.start_date)
                .FirstOrDefault();

            if (activeMembership is null)
                return null;

            return new UserMembershipDto
            {
                start_date = activeMembership.start_date,
                end_date = paidMemberships.Max(um => um.end_date)
            };
        }

        public async Task<PagedOrdersResponseDto> GetOrdersByUserIdAsync(int userId, int page, int pageSize)
        {
            page = Math.Max(page, 1);
            pageSize = Math.Clamp(pageSize, 5, 25);

            var query = _context.Orders
                .AsNoTracking()
                .Where(o => o.user.ID == userId);

            var totalCount = await query.CountAsync();
            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.user)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.product)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.membership)
                .Where(o => o.user.ID == userId)
                .OrderByDescending(o => o.created_at)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedOrdersResponseDto
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                Items = orders.Select(o => new OrderResponseDto
                {
                    Id = o.ID,
                    OrderNumber = o.order_number,
                    UserId = o.user.ID,
                    UserName = o.user.username,
                    OrderStatus = o.order_status.ToString(),
                    DeliveryType = o.delivery_type.ToString(),
                    PaymentMethod = o.payment_method,
                    TotalPrice = o.ordered_items.Sum(oi => oi.total_price),
                    CreatedAt = o.created_at,
                    OrderItems = o.ordered_items.Select(oi => new OrderItemResponseDto
                    {
                        Id = oi.ID,
                        ProductId = oi.productID,
                        ProductName = oi.product?.name,
                        MembershipId = oi.membershipID,
                        MembershipName = oi.membership?.Name,
                        Quantity = oi.quantity,
                        UnitPrice = oi.unit_price,
                        TotalPrice = oi.total_price
                    }).ToList()
                }).ToList()
            };
        }
    }
}
