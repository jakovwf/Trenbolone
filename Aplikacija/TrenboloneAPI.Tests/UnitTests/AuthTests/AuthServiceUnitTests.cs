using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services;
using TrenboloneAPI.Settings;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.AuthTests
{
    [Collection("Integration")]
    public class AuthServiceUnitTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedUserIds = new();
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;
            _context = new ProjContext(options);
            await _context.Database.OpenConnectionAsync();
        }

        public async Task DisposeAsync()
        {
            if (_insertedUserIds.Any())
            {
                var refreshTokens = await _context.RefreshTokens
                    .Where(rt => _insertedUserIds.Contains(rt.UserId))
                    .ToListAsync();
                _context.RefreshTokens.RemoveRange(refreshTokens);
                await _context.SaveChangesAsync();

                var users = await _context.Users
                    .IgnoreQueryFilters()
                    .Where(u => _insertedUserIds.Contains(u.ID))
                    .ToListAsync();
                _context.Users.RemoveRange(users);
                await _context.SaveChangesAsync();
            }

            await _context.DisposeAsync();
        }

        private AuthService CreateAuthService()
        {
            var jwtSettings = Options.Create(new JwtSettings
            {
                SecretKey = "test-only-jwt-key-not-a-real-secret-0123456789",
                Issuer = "TrenboloneAPI",
                Audience = "TrenboloneApp",
                AccessTokenExpiryMinutes = 15,
                RefreshTokenExpiryDays = 7
            });

            var jwtService = new JwtService(jwtSettings);
            return new AuthService(_context, jwtService, jwtSettings);
        }

        private CreateUserDto CreateTestUserDto(string username = "testuser", string email = "test@test.com")
        {
            return new CreateUserDto
            {
                username = username,
                email = email,
                password = "Test123!",
                first_name = "Test",
                last_name = "Korisnik",
                phonenumber = "0601234567",
                adresa = "Test adresa",
                type = "Korisnik"
            };
        }

        private async Task<AuthResponseDto?> RegisterAndTrack(string username, string email)
        {
            var service = CreateAuthService();
            var result = await service.RegisterAsync(CreateTestUserDto(username, email));
            if (result != null)
            {
                var user = await _context.Users
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(u => u.email == email);
                if (user != null)
                    _insertedUserIds.Add(user.ID);
            }
            return result;
        }

        // TS_A1
        [Fact]
        public async Task RegisterAsync_ValidniPodaci_VracaAuthResponse()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var result = await RegisterAndTrack($"testuser{uniqueTag}", $"test{uniqueTag}@test.com");

            Assert.NotNull(result);
            Assert.NotNull(result.AccessToken);
            Assert.NotNull(result.RefreshToken);
        }

        // TS_A2
        [Fact]
        public async Task RegisterAsync_DuplikatEmail_VracaNull()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await RegisterAndTrack($"user1{uniqueTag}", $"isti{uniqueTag}@email.com");

            var service = CreateAuthService();
            var result = await service.RegisterAsync(CreateTestUserDto($"user2{uniqueTag}", $"isti{uniqueTag}@email.com"));

            Assert.Null(result);
        }

        // TS_A3
        [Fact]
        public async Task RegisterAsync_DuplikatUsername_VracaNull()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await RegisterAndTrack($"istiuser{uniqueTag}", $"prvi{uniqueTag}@email.com");

            var service = CreateAuthService();
            var result = await service.RegisterAsync(CreateTestUserDto($"istiuser{uniqueTag}", $"drugi{uniqueTag}@email.com"));

            Assert.Null(result);
        }

        // TS_A4
        [Fact]
        public async Task LoginAsync_TacniPodaci_VracaAuthResponse()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await RegisterAndTrack($"loginuser{uniqueTag}", $"login{uniqueTag}@test.com");

            var service = CreateAuthService();
            var result = await service.LoginAsync(new LoginDto
            {
                usernameOrEmail = $"login{uniqueTag}@test.com",
                password = "Test123!"
            });

            Assert.NotNull(result);
            Assert.NotNull(result.AccessToken);
        }

        // TS_A5
        [Fact]
        public async Task LoginAsync_PogresnаLozinka_VracaNull()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await RegisterAndTrack($"user5{uniqueTag}", $"user5{uniqueTag}@test.com");

            var service = CreateAuthService();
            var result = await service.LoginAsync(new LoginDto
            {
                usernameOrEmail = $"user5{uniqueTag}@test.com",
                password = "pogresna_lozinka"
            });

            Assert.Null(result);
        }

        // TS_A6
        [Fact]
        public async Task LoginAsync_NepostojеciKorisnik_VracaNull()
        {
            var service = CreateAuthService();
            var result = await service.LoginAsync(new LoginDto
            {
                usernameOrEmail = "nepostojeci@test.com",
                password = "Test123!"
            });

            Assert.Null(result);
        }

        // TS_A7
        [Fact]
        public async Task LoginAsync_KoristenjeUsername_VracaAuthResponse()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await RegisterAndTrack($"mojusername{uniqueTag}", $"mojmail{uniqueTag}@test.com");

            var service = CreateAuthService();
            var result = await service.LoginAsync(new LoginDto
            {
                usernameOrEmail = $"mojusername{uniqueTag}",
                password = "Test123!"
            });

            Assert.NotNull(result);
        }

        // TS_A8
        [Fact]
        public async Task LogoutAsync_ValidanToken_VracaTrue()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var authResponse = await RegisterAndTrack($"logoutuser{uniqueTag}", $"logout{uniqueTag}@test.com");

            var service = CreateAuthService();
            var result = await service.LogoutAsync(authResponse!.RefreshToken);

            Assert.True(result);
        }

        // TS_A9
        [Fact]
        public async Task LogoutAsync_NevalidanToken_VracaFalse()
        {
            var service = CreateAuthService();
            var result = await service.LogoutAsync("nepostojeci-token-123");

            Assert.False(result);
        }

        // TS_A10
        [Fact]
        public async Task RefreshAsync_ValidanToken_VracaNoviAuthResponse()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var authResponse = await RegisterAndTrack($"refreshuser{uniqueTag}", $"refresh{uniqueTag}@test.com");

            var service = CreateAuthService();
            var result = await service.RefreshAsync(authResponse!.RefreshToken);

            Assert.NotNull(result);
            Assert.NotNull(result.AccessToken);
        }

        // TS_A11
        [Fact]
        public async Task RefreshAsync_NevalidanToken_VracaNull()
        {
            var service = CreateAuthService();
            var result = await service.RefreshAsync("nepostojeci-refresh-token");

            Assert.Null(result);
        }

        // TS_A12
        [Fact]
        public async Task RefreshAsync_NakonLogout_VracaNull()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var authResponse = await RegisterAndTrack($"logoutrefresh{uniqueTag}", $"logoutrefresh{uniqueTag}@test.com");

            var service = CreateAuthService();
            await service.LogoutAsync(authResponse!.RefreshToken);

            var result = await service.RefreshAsync(authResponse.RefreshToken);

            Assert.Null(result);
        }
    }
}