using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.UserMembershipTests
{
    [Collection("Integration")]
    public class UserMembershipServiceUnitTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedUserIds = new();
        private readonly List<int> _insertedMembershipIds = new();
        private readonly List<int> _insertedUserMembershipIds = new();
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
            if (_insertedUserMembershipIds.Any())
            {
                var userMemberships = await _context.UserMemberships
                    .Where(um => _insertedUserMembershipIds.Contains(um.ID))
                    .ToListAsync();
                _context.UserMemberships.RemoveRange(userMemberships);
                await _context.SaveChangesAsync();
            }

            if (_insertedMembershipIds.Any())
            {
                var memberships = await _context.Memberships
                    .IgnoreQueryFilters()
                    .Where(m => _insertedMembershipIds.Contains(m.Id))
                    .ToListAsync();
                _context.Memberships.RemoveRange(memberships);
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

        private async Task<Membership> CreateTestMembership(int days = 30, double price = 2000)
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var membership = new Membership
            {
                Name = $"Clanarina{uniqueTag}",
                DurationDays = days,
                Price = price,
                Description = "opis",
                IsActive = true,
                IsDeleted = false
            };
            _context.Memberships.Add(membership);
            await _context.SaveChangesAsync();
            _insertedMembershipIds.Add(membership.Id);
            return membership;
        }

        private async Task<UserMemberships> CreateTestUserMembership(
            int userId, int membershipId,
            DateTime? startDate = null, DateTime? endDate = null,
            string paymentStatus = "paid")
        {
            var start = startDate ?? DateTime.UtcNow.AddDays(-5);
            var end = endDate ?? DateTime.UtcNow.AddDays(25);

            var userMembership = new UserMemberships
            {
                user_id = userId,
                membership_id = membershipId,
                start_date = start,
                end_date = end,
                payment_status = paymentStatus,
                payment_method = "card"
            };
            _context.UserMemberships.Add(userMembership);
            await _context.SaveChangesAsync();
            _insertedUserMembershipIds.Add(userMembership.ID);
            return userMembership;
        }

        // TS_UM1
        [Fact]
        public async Task GetAllAsync_ImaClanarina_VracaListu()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            var membership = await CreateTestMembership();
            await CreateTestUserMembership(user1.ID, membership.Id);
            await CreateTestUserMembership(user2.ID, membership.Id);

            var service = new UserMembershipService(_context);
            var result = await service.GetAllAsync();

            Assert.True(result.Count() >= 2);
        }

        // TS_UM2
        [Fact]
        public async Task GetByIdAsync_ClanarinaPostoji_VracaClanarinu()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership();
            var userMembership = await CreateTestUserMembership(user.ID, membership.Id);

            var service = new UserMembershipService(_context);
            var result = await service.GetByIdAsync(userMembership.ID);

            Assert.NotNull(result);
            Assert.Equal(user.ID, result.UserId);
        }

        // TS_UM3
        [Fact]
        public async Task GetByIdAsync_ClanarinaNePostoji_VracaNull()
        {
            var service = new UserMembershipService(_context);
            var result = await service.GetByIdAsync(-9999);
            Assert.Null(result);
        }

        // TS_UM4
        [Fact]
        public async Task GetActiveByUseridAsync_AktivnaClanarina_VracaClanarinu()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership();
            await CreateTestUserMembership(user.ID, membership.Id,
                startDate: DateTime.UtcNow.AddDays(-5),
                endDate: DateTime.UtcNow.AddDays(25),
                paymentStatus: "paid");

            var service = new UserMembershipService(_context);
            var result = await service.GetActiveByUseridAsync(user.ID);

            Assert.NotNull(result);
            Assert.Equal("paid", result.PaymentStatus);
        }

        // TS_UM5
        [Fact]
        public async Task GetActiveByUseridAsync_NemaAktivneClanarine_VracaNull()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership();
            await CreateTestUserMembership(user.ID, membership.Id,
                startDate: DateTime.UtcNow.AddDays(-60),
                endDate: DateTime.UtcNow.AddDays(-30),
                paymentStatus: "paid");

            var service = new UserMembershipService(_context);
            var result = await service.GetActiveByUseridAsync(user.ID);

            Assert.Null(result);
        }

        // TS_UM6
        [Fact]
        public async Task IsMembershipValidAsync_AktivnaClanarina_VracaTrue()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership();
            await CreateTestUserMembership(user.ID, membership.Id,
                startDate: DateTime.UtcNow.AddDays(-5),
                endDate: DateTime.UtcNow.AddDays(25));

            var service = new UserMembershipService(_context);
            var result = await service.IsMembershipValidAsync(user.ID);

            Assert.True(result);
        }

        // TS_UM7
        [Fact]
        public async Task IsMembershipValidAsync_IsteklaClanarina_VracaFalse()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership();
            await CreateTestUserMembership(user.ID, membership.Id,
                startDate: DateTime.UtcNow.AddDays(-40),
                endDate: DateTime.UtcNow.AddDays(-10));

            var service = new UserMembershipService(_context);
            var result = await service.IsMembershipValidAsync(user.ID);

            Assert.False(result);
        }

        // TS_UM8
        [Fact]
        public async Task IsMembershipValidAsync_NemaClanarine_VracaFalse()
        {
            var service = new UserMembershipService(_context);
            var result = await service.IsMembershipValidAsync(-9999);
            Assert.False(result);
        }

        // TS_UM9
        [Fact]
        public async Task CreateAsync_ValidniPodaci_KreiraClanarinu()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership(30, 2000);

            var service = new UserMembershipService(_context);
            var dto = new CreateUserMembershipDto
            {
                UserId = user.ID,
                MembershipId = membership.Id
            };

            var result = await service.CreateAsync(dto);
            if (result != null) _insertedUserMembershipIds.Add(result.Id);

            Assert.NotNull(result);
            Assert.Equal(user.ID, result.UserId);
        }

        // TS_UM10
        [Fact]
        public async Task CreateAsync_NepostojeCaClanarinа_BacaGresku()
        {
            var user = await CreateTestUser();

            var service = new UserMembershipService(_context);
            var dto = new CreateUserMembershipDto
            {
                UserId = user.ID,
                MembershipId = -9999
            };

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateAsync(dto));
        }

        // TS_UM11
        [Fact]
        public async Task CreateAsync_DatumIsteka_IspravnoIzracunat()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership(30, 2000);

            var service = new UserMembershipService(_context);
            var dto = new CreateUserMembershipDto
            {
                UserId = user.ID,
                MembershipId = membership.Id
            };

            var pre = DateTime.UtcNow;
            var result = await service.CreateAsync(dto);
            if (result != null) _insertedUserMembershipIds.Add(result.Id);
            var posle = DateTime.UtcNow;

            var ocekivaniIstetak = pre.AddDays(30);
            Assert.True(result!.EndDate >= ocekivaniIstetak.AddSeconds(-5));
            Assert.True(result.EndDate <= posle.AddDays(30).AddSeconds(5));
        }

        [Fact]
        public async Task CreateAsync_KorisnikImaAktivnuClanarinu_ProduzavaOdPostojecegKraja()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership(30, 2000);
            var now = DateTime.UtcNow;
            var existingEnd = now.AddDays(10);

            await CreateTestUserMembership(
                user.ID,
                membership.Id,
                startDate: now.AddDays(-20),
                endDate: existingEnd,
                paymentStatus: "paid");

            var service = new UserMembershipService(_context);
            var result = await service.CreateAsync(new CreateUserMembershipDto
            {
                UserId = user.ID,
                MembershipId = membership.Id
            });
            _insertedUserMembershipIds.Add(result.Id);

            Assert.Equal(existingEnd, result.StartDate, TimeSpan.FromSeconds(1));
            Assert.Equal(existingEnd.AddDays(30), result.EndDate, TimeSpan.FromSeconds(1));
        }
    }
}
