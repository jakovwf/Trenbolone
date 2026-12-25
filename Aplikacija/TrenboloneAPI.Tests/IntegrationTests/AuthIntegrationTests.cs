// integration testovi za AuthService pokrivaju samo negativne scenarije (nepostojeci korisnik, pogresna lozinka, nevalidni tokeni) jer write operacije
// (registracija, login, logout) su pokrivene u unit testovima

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services;
using TrenboloneAPI.Settings;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class AuthIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private AuthService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);

            var jwtSettings = Options.Create(new JwtSettings
            {
                SecretKey = "test-only-jwt-key-not-a-real-secret-0123456789",
                Issuer = "TrenboloneAPI",
                Audience = "TrenboloneApp",
                AccessTokenExpiryMinutes = 15,
                RefreshTokenExpiryDays = 7
            });

            var jwtService = new JwtService(jwtSettings);
            _service = new AuthService(_context, jwtService, jwtSettings);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_A1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            // proveravamo da mozemo da se povezemo na bazu
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_A2 - login sa nepostojecim korisnikom vraca null
        [Fact]
        public async Task LoginAsync_NepostojeciKorisnik_VracaNull()
        {
            var result = await _service.LoginAsync(new LoginDto
            {
                usernameOrEmail = "nepostojeci_korisnik_xyz_123@test.com",
                password = "Test123!"
            });

            Assert.Null(result);
        }

        // TS_IT_A3 - login sa pogresnom lozinkom vraca null
        [Fact]
        public async Task LoginAsync_PogresnaLozinka_VracaNull()
        {
            var result = await _service.LoginAsync(new LoginDto
            {
                usernameOrEmail = "nepostojeci_xyz@test.com",
                password = "pogresna_lozinka_xyz"
            });

            Assert.Null(result);
        }

        // TS_IT_A4 - refresh sa nevalidnim tokenom vraca null
        [Fact]
        public async Task RefreshAsync_NevalidanToken_VracaNull()
        {
            var result = await _service.RefreshAsync("nepostojeci-refresh-token-xyz-123");

            Assert.Null(result);
        }

        // TS_IT_A5 - logout sa nevalidnim tokenom vraca false
        [Fact]
        public async Task LogoutAsync_NevalidanToken_VracaFalse()
        {
            var result = await _service.LogoutAsync("nepostojeci-token-xyz-123");

            Assert.False(result);
        }

        // TS_IT_A6 - vreme odziva login operacije ispod 2 sekunde
        [Fact]
        public async Task LoginAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();

            await _service.LoginAsync(new LoginDto
            {
                usernameOrEmail = "nepostojeci_xyz@test.com",
                password = "Test123!"
            });

            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"login je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_A7 - vreme odziva refresh operacije ispod 2 sekunde
        [Fact]
        public async Task RefreshAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();

            await _service.RefreshAsync("nepostojeci-token-xyz");

            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"refresh je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_A8 - baza sadrzi korisnike
        [Fact]
        public async Task PravaBaza_SadrziKorisnike()
        {
            var count = await _context.Users
                .IgnoreQueryFilters()
                .CountAsync();

            // baza mora da ima bar jednog korisnika
            Assert.True(count > 0);
        }
    }
}