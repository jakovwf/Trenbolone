using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Interfaces;
using TrenboloneAPI.Settings;
using TrenboloneAPI.Validation;

namespace TrenboloneAPI.Services
{
    public class AuthService : IAuthService
    {
        private readonly ProjContext _context;
        private readonly JwtService _jwtService;
        private readonly JwtSettings _jwtSettings;

        public AuthService(ProjContext context, JwtService jwtService, IOptions<JwtSettings> jwtSettings)
        {
            _context = context;
            _jwtService = jwtService;
            _jwtSettings = jwtSettings.Value;
        }

        public async Task<AuthResponseDto?> RegisterAsync(CreateUserDto userDto)
        {
            var username = NormalizeUsername(userDto.username);
            var email = NormalizeEmail(userDto.email);
            var address = UserInputNormalizer.NormalizeAddress(userDto.adresa);
            var phoneNumber = UserInputNormalizer.NormalizePhoneNumber(userDto.phonenumber);

            if (await _context.Users.AnyAsync(u =>
                    u.normalized_email == email || u.normalized_username == username))
                return null;

            var user = new User
            {
                username      = username,
                normalized_username = username,
                email         = email,
                normalized_email = email,
                password      = BCrypt.Net.BCrypt.HashPassword(userDto.password),
                first_name    = userDto.first_name.Trim(),
                last_name     = userDto.last_name.Trim(),
                phonenumber   = phoneNumber,
                adresa        = address,
                qr_code_token = Guid.NewGuid().ToString(),
                type          = user_type.Korisnik
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return await CreateAuthResponse(user);
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginDto loginDto)
        {
            var identifier = loginDto.usernameOrEmail.Trim().ToLowerInvariant();

            var user = await _context.Users
                .Include(p=>p.user_memberships!)
                .ThenInclude(p=>p.membership)
                .FirstOrDefaultAsync(u =>
                    !u.is_deleted &&
                    (u.normalized_email == identifier || u.normalized_username == identifier));

            if (user is null || !BCrypt.Net.BCrypt.Verify(loginDto.password, user.password))
                return null;

            if (user.type == user_type.Trener)
            {
                var profile = await _context.TrainerProfiles
                    .FirstOrDefaultAsync(p => p.user_id == user.ID);

                if (profile is not null)
                    profile.is_online = true;
            }

            return await CreateAuthResponse(user);
        }

        public async Task<AuthResponseDto?> RefreshAsync(string refreshToken)
        {
            var stored = await _context.RefreshTokens
                .Include(r => r.User)
                    .ThenInclude(u => u.user_memberships!)
                    .ThenInclude(um => um.membership)
                .FirstOrDefaultAsync(r => r.Token == refreshToken);

            // Token ne postoji, istekao ili povučen
            if (stored is null || !stored.IsActive)
                return null;

            stored.IsRevoked = true;

            var newRefreshToken = new RefreshToken
            {
                Token     = _jwtService.GenerateRefreshToken(),
                UserId    = stored.UserId,
                ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryDays)
            };

            _context.RefreshTokens.Add(newRefreshToken);
            await _context.SaveChangesAsync();

            return new AuthResponseDto
            {
                AccessToken   = _jwtService.GenerateAccessToken(stored.User),
                User          = MapToResponseDto(stored.User),
                RefreshToken  = newRefreshToken.Token
            };
        }

        public async Task<bool> LogoutAsync(string refreshToken)
        {
            var stored = await _context.RefreshTokens
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Token == refreshToken);

            if (stored is null) return false;

            stored.IsRevoked = true;

            if (stored.User.type == user_type.Trener)
            {
                var profile = await _context.TrainerProfiles
                    .FirstOrDefaultAsync(p => p.user_id == stored.UserId);

                if (profile is not null)
                    profile.is_online = false;
            }

            await _context.SaveChangesAsync();
            return true;
        }

        private async Task<AuthResponseDto> CreateAuthResponse(User user)
        {
            var oldTokens = await _context.RefreshTokens
                .Where(r => r.UserId == user.ID && !r.IsRevoked)
                .ToListAsync();
            oldTokens.ForEach(t => t.IsRevoked = true);

            var refreshToken = new RefreshToken
            {
                Token     = _jwtService.GenerateRefreshToken(),
                UserId    = user.ID,
                ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryDays)
            };

            _context.RefreshTokens.Add(refreshToken);
            await _context.SaveChangesAsync();

            return new AuthResponseDto
            {
                AccessToken  = _jwtService.GenerateAccessToken(user),
                User         = MapToResponseDto(user),
                RefreshToken = refreshToken.Token
            };
        }

        private static UserResponseDto MapToResponseDto(User user) => new()
        {
            Id              = user.ID,
            username        = user.username,
            email           = user.email,
            first_name      = user.first_name,
            last_name       = user.last_name,
            phonenumber     = user.phonenumber,
           adresa = user.adresa ?? string.Empty,
            profile_img_url = user.profile_img_url,
            qr_code_token   = user.qr_code_token,
            type            = user.type.ToString(),
            is_active       = user.is_active,
            created_at      = user.created_at,
            userMembership = MapActiveMembershipPeriod(user)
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

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
        private static string NormalizeUsername(string username) => username.Trim().ToLowerInvariant();

        public async Task<AuthResponseDto?> RegisterWorkerAsync(CreateWorkerDto workerDto)
        {
            var username = NormalizeUsername(workerDto.username);
            var email = NormalizeEmail(workerDto.email);
            var address = UserInputNormalizer.NormalizeAddress(workerDto.adresa);
            var phoneNumber = UserInputNormalizer.NormalizePhoneNumber(workerDto.phonenumber);

            if (await _context.Users.AnyAsync(u =>
                    u.normalized_email == email || u.normalized_username == username))
                return null;

            var user = new User
            {
                username            = username,
                normalized_username = username,
                email               = email,
                normalized_email    = email,
                password            = BCrypt.Net.BCrypt.HashPassword(workerDto.password),
                first_name          = workerDto.first_name.Trim(),
                last_name           = workerDto.last_name.Trim(),
                phonenumber         = phoneNumber,
                adresa              = address,
                qr_code_token       = Guid.NewGuid().ToString(),
                type                = user_type.Radnik
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return await CreateAuthResponse(user);
        }

            }
}
