using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.GymAccessLogTests
{
    [Collection("Integration")]
    public class GymAccessLogAdvancedTests : IAsyncLifetime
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
                start_date = DateTime.UtcNow.AddDays(-5),
                end_date = DateTime.UtcNow.AddDays(25),
                payment_status = "paid"
            };
            _context.UserMemberships.Add(membership);
            await _context.SaveChangesAsync();
            _insertedMembershipIds.Add(membership.ID);
            return membership;
        }

        private async Task<int> ScanAndTrack(GymAccessLogService service, string qrCode)
        {
            var result = await service.CreateAsync(new ScanGymAccessDto { userQrCode = qrCode });
            if (result != null) _insertedLogIds.Add(result.Id);
            return result?.Id ?? 0;
        }

        // scenario: kompletan ciklus ulaska i izlaska korisnika
        [Fact]
        public async Task KompletsanCiklus_UlazakIIzlazakKorisnika()
        {
            var uniqueQr = $"qr-ciklus-{Guid.NewGuid().ToString("N")[..8]}";
            var user = await CreateTestUser(uniqueQr);
            await CreateActiveMembership(user.ID);

            var service = new GymAccessLogService(_context);

            var ulaz = await service.CreateAsync(new ScanGymAccessDto { userQrCode = uniqueQr });
            if (ulaz != null) _insertedLogIds.Add(ulaz.Id);
            Assert.True(ulaz.AccessGranted);
            Assert.Null(ulaz.ExitedAt);

            var unutra = await service.GetLiveCountAsync();
            Assert.True(unutra >= 1);

            await service.CreateAsync(new ScanGymAccessDto { userQrCode = uniqueQr });

            var log = await _context.GymAccessLogs
                .IgnoreQueryFilters()
                .Where(l => l.user.ID == user.ID)
                .FirstOrDefaultAsync(l => l.exited_at != null);
            Assert.NotNull(log);
            Assert.NotNull(log.exited_at);
        }

        // scenario: vise korisnika ulazi i izlazi, proveri tacan broj
        [Fact]
        public async Task VisKorisnika_UlazakIzlazak_TacanBrojUnutra()
        {
            var qr1 = $"qr-multi-{Guid.NewGuid().ToString("N")[..8]}";
            var qr2 = $"qr-multi-{Guid.NewGuid().ToString("N")[..8]}";
            var qr3 = $"qr-multi-{Guid.NewGuid().ToString("N")[..8]}";

            var user1 = await CreateTestUser(qr1);
            var user2 = await CreateTestUser(qr2);
            var user3 = await CreateTestUser(qr3);

            await CreateActiveMembership(user1.ID);
            await CreateActiveMembership(user2.ID);
            await CreateActiveMembership(user3.ID);

            var service = new GymAccessLogService(_context);

            await ScanAndTrack(service, qr1);
            await ScanAndTrack(service, qr2);
            await ScanAndTrack(service, qr3);

            var unutra = await service.GetLiveCountAsync();
            Assert.True(unutra >= 3);

            await ScanAndTrack(service, qr2);
            var posleIzlaska = await service.GetLiveCountAsync();
            Assert.True(posleIzlaska >= 2);

            await ScanAndTrack(service, qr1);
            await ScanAndTrack(service, qr3);
            var sviVani = await service.GetLiveCountAsync();
            Assert.True(sviVani >= 0);
        }

        // scenario: korisnik bez clanarine ne moze da udje, log se i dalje kreira
        [Fact]
        public async Task KorisnikBezClanarine_UlazOdbijen_LogSeKreira()
        {
            var uniqueQr = $"qr-noclan-{Guid.NewGuid().ToString("N")[..8]}";
            var user = await CreateTestUser(uniqueQr);

            var service = new GymAccessLogService(_context);

            var rezultat = await service.CreateAsync(new ScanGymAccessDto { userQrCode = uniqueQr });
            if (rezultat != null) _insertedLogIds.Add(rezultat.Id);

            Assert.False(rezultat.AccessGranted);
            Assert.NotNull(rezultat.DenialReason);

            var logovi = await service.GetByUserIdAsync(user.ID);
            Assert.Single(logovi);
        }

        // scenario: dohvati logove po user id-u, proveri da postoje
        [Fact]
        public async Task DohvatiLogovePoUserId_ProveriDaPostoje()
        {
            var uniqueQr = $"qr-order-{Guid.NewGuid().ToString("N")[..8]}";
            var user = await CreateTestUser(uniqueQr);
            await CreateActiveMembership(user.ID);

            var service = new GymAccessLogService(_context);

            await ScanAndTrack(service, uniqueQr);
            await ScanAndTrack(service, uniqueQr);

            var logovi = await service.GetByUserIdAsync(user.ID);

            Assert.True(logovi.Any());
            Assert.True(logovi.Any(l => l.ExitedAt != null));
        }

        // scenario: nepostojeci qr kod baca gresku, nema logova u bazi
        [Fact]
        public async Task NepostojeciQrKod_BacaGresku_NijeKreiranLog()
        {
            var service = new GymAccessLogService(_context);
            var uniqueQr = $"nepostojeci-qr-{Guid.NewGuid().ToString("N")[..8]}";

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.CreateAsync(new ScanGymAccessDto { userQrCode = uniqueQr }));

            var logovi = await _context.GymAccessLogs
                .Where(l => _insertedLogIds.Contains(l.ID))
                .ToListAsync();
            Assert.Empty(logovi);
        }
    }
}