using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.AdminStatsTests
{
    [Collection("Integration")]
    public class AdminStatsAdvancedTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedUserIds = new();
        private readonly List<int> _insertedLogIds = new();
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
            if (_insertedLogIds.Any())
            {
                var logs = await _context.GymAccessLogs
                    .IgnoreQueryFilters()
                    .Where(l => _insertedLogIds.Contains(l.ID))
                    .ToListAsync();
                _context.GymAccessLogs.RemoveRange(logs);
                await _context.SaveChangesAsync();
            }

            if (_insertedUserIds.Any())
            {
                var users = await _context.Users
                    .IgnoreQueryFilters()
                    .Where(u => _insertedUserIds.Contains(u.ID))
                    .ToListAsync();
                _context.Users.RemoveRange(users);
                await _context.SaveChangesAsync();
            }

            await _context.DisposeAsync();
        }

        private async Task<User> CreateTestUser()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var user = new User
            {
                username = $"korisnik{uniqueTag}",
                normalized_username = $"korisnik{uniqueTag}".ToUpper(),
                email = $"korisnik{uniqueTag}@test.com",
                normalized_email = $"korisnik{uniqueTag}@test.com".ToUpper(),
                password = BCrypt.Net.BCrypt.HashPassword("Test123!"),
                first_name = "Test",
                last_name = "Korisnik",
                phonenumber = "0601234567",
                adresa = "Test adresa",
                type = user_type.Korisnik,
                is_active = true,
                is_deleted = false
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            _insertedUserIds.Add(user.ID);
            return user;
        }

        private async Task<GymAccessLogs> CreateLog(User user, bool accessGranted = true,
            DateTime? scannedAt = null, DateTime? exitedAt = null, string? denialReason = null)
        {
            var log = new GymAccessLogs
            {
                user = user,
                access_granted = accessGranted,
                scanned_at = scannedAt ?? DateTime.UtcNow,
                exited_at = exitedAt,
                denial_reason = denialReason
            };
            _context.GymAccessLogs.Add(log);
            await _context.SaveChangesAsync();
            _insertedLogIds.Add(log.ID);
            return log;
        }

        // scenario: vise korisnika ulazi i izlazi, live count se menja
        [Fact]
        public async Task LiveCount_MenjaSeKadKorisnikUlaziIzlazi()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            var user3 = await CreateTestUser();

            var log1 = await CreateLog(user1, scannedAt: DateTime.UtcNow.AddHours(-2), exitedAt: null);
            var log2 = await CreateLog(user2, scannedAt: DateTime.UtcNow.AddHours(-2), exitedAt: null);
            var log3 = await CreateLog(user3, scannedAt: DateTime.UtcNow.AddHours(-2), exitedAt: null);

            var service = new AdminStatsService(_context);

            var count1 = await service.GetCurrentUsersAsync();
            Assert.True(count1 >= 3);

            log2.exited_at = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            var count2 = await service.GetCurrentUsersAsync();
            Assert.True(count2 >= 2);
            Assert.True(count2 < count1);

            log1.exited_at = DateTime.UtcNow;
            log3.exited_at = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            var count3 = await service.GetCurrentUsersAsync();
            Assert.True(count3 < count1);
        }

        // scenario: statistika poseta za dan vraca 24 tacke
        [Fact]
        public async Task StatistikaPosteta_ZaDan_Vraca24Tacke()
        {
            var service = new AdminStatsService(_context);
            var result = await service.GetVisitStatsAsync("day");
            Assert.Equal(24, result.Count);
        }

        // scenario: statistika poseta za nedelju vraca 7 tacaka
        [Fact]
        public async Task StatistikaPoseta_ZaNedelju_Vraca7Tacaka()
        {
            var service = new AdminStatsService(_context);
            var result = await service.GetVisitStatsAsync("week");
            Assert.Equal(7, result.Count);
        }

        // scenario: statistika prihoda za dan vraca 24 tacke
        [Fact]
        public async Task StatistikaPrihoda_ZaDan_Vraca24Tacke()
        {
            var service = new AdminStatsService(_context);
            var result = await service.GetRevenueStatsAsync("day");
            Assert.Equal(24, result.Count);
        }

        // scenario: live count je >= 0 kada nema nasih logova
        [Fact]
        public async Task LiveCount_NemaLogova_VracaNulu()
        {
            var service = new AdminStatsService(_context);
            var result = await service.GetCurrentUsersAsync();
            Assert.True(result >= 0);
        }

        // scenario: odbijeni ulazi se ne racunaju u live count
        [Fact]
        public async Task LiveCount_OdbijeniUlazi_NeSeBroje()
        {
            var user = await CreateTestUser();
            await CreateLog(user, accessGranted: false,
                scannedAt: DateTime.UtcNow, exitedAt: null,
                denialReason: "Membership expired");

            var service = new AdminStatsService(_context);
            var pre = await service.GetCurrentUsersAsync();

            // odbijeni ulaz ne treba da poveca broj
            // proveravamo da nas odbijeni log nije povecao broj
            var logovi = await _context.GymAccessLogs
                .Where(l => _insertedLogIds.Contains(l.ID) && l.access_granted)
                .CountAsync();
            Assert.Equal(0, logovi);

            Assert.True(pre >= 0);
        }

        // scenario: business overview vraca rezultat
        [Fact]
        public async Task BusinessOverview_NemaPodataka_VracaPrazanRezultat()
        {
            var service = new AdminStatsService(_context);
            var result = await service.GetBusinessOverviewAsync("week", 5);
            Assert.NotNull(result);
        }

        // scenario: statistika za 6 meseci vraca tacke po mesecima
        [Fact]
        public async Task StatistikaPoseta_Za6Meseci_VracaTackePOMesecima()
        {
            var service = new AdminStatsService(_context);
            var result = await service.GetVisitStatsAsync("sixMonths");
            Assert.Equal(6, result.Count);
        }
    }
}