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
    public class AuthAdvancedTests : IAsyncLifetime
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

        private CreateUserDto CreateTestUserDto(string suffix)
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            return new CreateUserDto
            {
                username = $"testuser_{suffix}_{uniqueTag}",
                email = $"testuser_{suffix}_{uniqueTag}@test.com",
                password = "Test123!",
                first_name = "Test",
                last_name = "Korisnik",
                phonenumber = "0601234567",
                adresa = "Test adresa",
                type = "Korisnik"
            };
        }

        private async Task<AuthResponseDto?> RegisterAndTrack(CreateUserDto dto)
        {
            var service = CreateAuthService();
            var result = await service.RegisterAsync(dto);
            if (result != null)
            {
                var user = await _context.Users
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(u => u.email == dto.email);
                if (user != null)
                    _insertedUserIds.Add(user.ID);
            }
            return result;
        }

        // scenario: registracija, login, refresh, logout - kompletan auth ciklus
        [Fact]
        public async Task KompletanAuthCiklus_RegistracijaLoginRefreshLogout()
        {
            var dto = CreateTestUserDto("ciklus");
            var registrovan = await RegisterAndTrack(dto);
            Assert.NotNull(registrovan);
            Assert.NotNull(registrovan.AccessToken);

            var service = CreateAuthService();

            var ulogovan = await service.LoginAsync(new LoginDto
            {
                usernameOrEmail = dto.email,
                password = "Test123!"
            });
            Assert.NotNull(ulogovan);

            var osvezen = await service.RefreshAsync(ulogovan.RefreshToken);
            Assert.NotNull(osvezen);
            Assert.NotNull(osvezen.AccessToken);

            var odjavljen = await service.LogoutAsync(osvezen.RefreshToken);
            Assert.True(odjavljen);

            var posleOdjave = await service.RefreshAsync(osvezen.RefreshToken);
            Assert.Null(posleOdjave);
        }

        // scenario: pokusaj registracije sa duplikat emailom i usernameom
        [Fact]
        public async Task Registracija_DuplikatEmailIUsername_ObaSluсajаVracajuNull()
        {
            var dto = CreateTestUserDto("duplikat");
            await RegisterAndTrack(dto);

            var service = CreateAuthService();

            var duplikatEmail = new CreateUserDto
            {
                username = $"drugacijeime_{Guid.NewGuid().ToString("N")[..8]}",
                email = dto.email,
                password = "Test123!",
                first_name = "Test",
                last_name = "Korisnik",
                phonenumber = "0601234567",
                adresa = "adresa",
                type = "Korisnik"
            };
            var rezultat1 = await service.RegisterAsync(duplikatEmail);
            Assert.Null(rezultat1);

            var duplikatUsername = new CreateUserDto
            {
                username = dto.username,
                email = $"drugaciji_{Guid.NewGuid().ToString("N")[..8]}@email.com",
                password = "Test123!",
                first_name = "Test",
                last_name = "Korisnik",
                phonenumber = "0601234567",
                adresa = "adresa",
                type = "Korisnik"
            };
            var rezultat2 = await service.RegisterAsync(duplikatUsername);
            Assert.Null(rezultat2);
        }

        // scenario: login sa emailom i sa usernameom, oba treba da rade
        [Fact]
        public async Task Login_SaEmailomISaUsernameom_ObaRade()
        {
            var dto = CreateTestUserDto("logintest");
            await RegisterAndTrack(dto);

            var service = CreateAuthService();

            var loginEmail = await service.LoginAsync(new LoginDto
            {
                usernameOrEmail = dto.email,
                password = "Test123!"
            });
            Assert.NotNull(loginEmail);

            var loginUsername = await service.LoginAsync(new LoginDto
            {
                usernameOrEmail = dto.username,
                password = "Test123!"
            });
            Assert.NotNull(loginUsername);
        }

        // scenario: vise neuspelih pokusaja logina sa pogresnom lozinkom
        [Fact]
        public async Task Login_VisePogresnahPokusaja_SviVracajuNull()
        {
            var dto = CreateTestUserDto("logintest2");
            await RegisterAndTrack(dto);

            var service = CreateAuthService();

            for (int i = 0; i < 5; i++)
            {
                var rezultat = await service.LoginAsync(new LoginDto
                {
                    usernameOrEmail = dto.email,
                    password = $"pogresna_lozinka_{i}"
                });
                Assert.Null(rezultat);
            }

            var ispravni = await service.LoginAsync(new LoginDto
            {
                usernameOrEmail = dto.email,
                password = "Test123!"
            });
            Assert.NotNull(ispravni);
        }

        // scenario: refresh token se menja nakon svakog osvezavanja
        [Fact]
        public async Task RefreshToken_NakonOsvezavanja_TokenSePromeni()
        {
            var dto = CreateTestUserDto("refreshtest");
            var registrovan = await RegisterAndTrack(dto);
            var stariToken = registrovan!.RefreshToken;

            var service = CreateAuthService();

            var osvezen = await service.RefreshAsync(stariToken);
            Assert.NotNull(osvezen);

            Assert.NotEqual(stariToken, osvezen.RefreshToken);

            var starim = await service.RefreshAsync(stariToken);
            Assert.Null(starim);
        }
    }
}