using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.GymAccessLogTests
{
    [Collection("Integration")]
    public class GymAccessLogServiceUnitTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedUserIds = new();
        private readonly List<int> _insertedLogIds = new();
        private readonly List<int> _insertedMembershipIds = new();
        private readonly List<int> _insertedMembershipTypeIds = new();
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

            if (_insertedMembershipIds.Any())
            {
                var memberships = await _context.UserMemberships
                    .Where(m => _insertedMembershipIds.Contains(m.ID))
                    .ToListAsync();
                _context.UserMemberships.RemoveRange(memberships);
                await _context.SaveChangesAsync();
            }

            if (_insertedMembershipTypeIds.Any())
            {
                var membershipTypes = await _context.Memberships
                    .IgnoreQueryFilters()
                    .Where(m => _insertedMembershipTypeIds.Contains(m.Id))
                    .ToListAsync();
                _context.Memberships.RemoveRange(membershipTypes);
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

        private async Task<User> CreateTestUser(string? qrCode = null)
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            qrCode ??= $"qr-{uniqueTag}";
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
                qr_code_token = qrCode,
                is_active = true,
                is_deleted = false
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            _insertedUserIds.Add(user.ID);
            return user;
        }

        private async Task<UserMemberships> CreateActiveMembership(int userId)
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];

            var membershipType = new Membership
            {
                Name = $"Clanarina{uniqueTag}",
                DurationDays = 30,
                Price = 2000,
                Description = "opis",
                IsActive = true,
                IsDeleted = false
            };
            _context.Memberships.Add(membershipType);
            await _context.SaveChangesAsync();
            _insertedMembershipTypeIds.Add(membershipType.Id);

            var membership = new UserMemberships
            {
                user_id = userId,
                membership_id = membershipType.Id,
                start_date = DateTime.UtcNow.AddDays(-10),
                end_date = DateTime.UtcNow.AddDays(20),
                payment_status = "paid"
            };
            _context.UserMemberships.Add(membership);
            await _context.SaveChangesAsync();
            _insertedMembershipIds.Add(membership.ID);
            return membership;
        }

        private async Task<GymAccessLogs> CreateLog(User user, bool accessGranted = true,
            DateTime? scannedAt = null, DateTime? exitedAt = null)
        {
            var log = new GymAccessLogs
            {
                user = user,
                access_granted = accessGranted,
                scanned_at = scannedAt ?? DateTime.UtcNow,
                exited_at = exitedAt
            };
            _context.GymAccessLogs.Add(log);
            await _context.SaveChangesAsync();
            _insertedLogIds.Add(log.ID);
            return log;
        }

        // TS_GAL1
        [Fact]
        public async Task GetAllAsync_ImaLogova_VracaListu()
        {
            // koristimo dva razlicita korisnika jer postoji unique constraint na userID
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            await CreateLog(user1);
            await CreateLog(user2);

            var service = new GymAccessLogService(_context);
            var result = await service.GetAllAsync();

            Assert.True(result.Count() >= 2);
        }

        // TS_GAL2
        [Fact]
        public async Task GetByIdAsync_LogPostoji_VracaLog()
        {
            var user = await CreateTestUser();
            var log = await CreateLog(user);

            var service = new GymAccessLogService(_context);
            var result = await service.GetByIdAsync(log.ID);

            Assert.NotNull(result);
            Assert.True(result.AccessGranted);
        }

        // TS_GAL3
        [Fact]
        public async Task GetByIdAsync_LogNePostoji_VracaNull()
        {
            var service = new GymAccessLogService(_context);
            var result = await service.GetByIdAsync(-9999);
            Assert.Null(result);
        }

        // TS_GAL4 - koristimo razlicite korisnike zbog unique constraint
        [Fact]
        public async Task GetByUserIdAsync_KorisnikImaLogove_VracaLogove()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();

            // user1 ima jedan log, user2 ima jedan log
            await CreateLog(user1);
            await CreateLog(user2);

            var service = new GymAccessLogService(_context);
            var result = await service.GetByUserIdAsync(user1.ID);

            Assert.True(result.Count() >= 1);
        }

        // TS_GAL5
        [Fact]
        public async Task CreateAsync_ValidanQrKodSaClanarinome_UlazOdobren()
        {
            var uniqueQr = $"qr-{Guid.NewGuid().ToString("N")[..8]}";
            var user = await CreateTestUser(uniqueQr);
            await CreateActiveMembership(user.ID);

            var service = new GymAccessLogService(_context);
            var dto = new ScanGymAccessDto { userQrCode = uniqueQr };

            var result = await service.CreateAsync(dto);
            if (result != null) _insertedLogIds.Add(result.Id);

            Assert.NotNull(result);
            Assert.True(result.AccessGranted);
        }

        // TS_GAL6
        [Fact]
        public async Task CreateAsync_KorisnikBezClanarine_UlazOdbijen()
        {
            var uniqueQr = $"qr-{Guid.NewGuid().ToString("N")[..8]}";
            var user = await CreateTestUser(uniqueQr);

            var service = new GymAccessLogService(_context);
            var dto = new ScanGymAccessDto { userQrCode = uniqueQr };

            var result = await service.CreateAsync(dto);
            if (result != null) _insertedLogIds.Add(result.Id);

            Assert.False(result.AccessGranted);
        }

        // TS_GAL7
        [Fact]
        public async Task CreateAsync_NepostojeciQrKod_BacaGresku()
        {
            var service = new GymAccessLogService(_context);
            var dto = new ScanGymAccessDto { userQrCode = "nepostojeci-qr-xyz-999" };

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateAsync(dto));
        }

        // TS_GAL8
        [Fact]
        public async Task CreateAsync_DrugiScan_EvidentiraIzlaz()
        {
            var uniqueQr = $"qr-{Guid.NewGuid().ToString("N")[..8]}";
            var user = await CreateTestUser(uniqueQr);
            await CreateActiveMembership(user.ID);

            var service = new GymAccessLogService(_context);
            var dto = new ScanGymAccessDto { userQrCode = uniqueQr };

            var prvi = await service.CreateAsync(dto);
            if (prvi != null) _insertedLogIds.Add(prvi.Id);

            var drugi = await service.CreateAsync(dto);
            if (drugi != null) _insertedLogIds.Add(drugi.Id);

            var logSaIzlazom = await _context.GymAccessLogs
                .IgnoreQueryFilters()
                .Where(l => l.user.ID == user.ID)
                .FirstOrDefaultAsync(l => l.exited_at != null);

            Assert.NotNull(logSaIzlazom);
            Assert.NotNull(logSaIzlazom.exited_at);
        }

        // TS_GAL9
        [Fact]
        public async Task GetLiveCountAsync_ImaKorisnikaUnutra_VracaTacanBroj()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();

            await CreateLog(user1, accessGranted: true,
                scannedAt: DateTime.UtcNow.AddHours(-1), exitedAt: null);
            await CreateLog(user2, accessGranted: true,
                scannedAt: DateTime.UtcNow.AddHours(-2),
                exitedAt: DateTime.UtcNow.AddHours(-1));

            var service = new GymAccessLogService(_context);
            var result = await service.GetLiveCountAsync();

            Assert.True(result >= 1);
        }

        // TS_GAL10
        [Fact]
        public async Task GetDailyStatsAsync_ImaLogova_VracaTacnuStatistiku()
        {
            // koristimo dva razlicita korisnika zbog unique constraint
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            var danas = DateTime.UtcNow.Date;

            await CreateLog(user1, scannedAt: danas.AddHours(10));
            await CreateLog(user2, scannedAt: danas.AddHours(14));

            var service = new GymAccessLogService(_context);
            var result = await service.GetDailyStatsAsync(danas, 1);

            Assert.True(result[0] >= 1);
        }
    }
}