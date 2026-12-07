using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.UserTests
{
    [Collection("Integration")]
    public class UserServiceUnitTests : IAsyncLifetime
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

        private async Task<User> CreateTestUser(string username = "testuser",
            string email = "test@test.com", bool isDeleted = false)
        {
            var user = new User
            {
                username = username,
                normalized_username = username.ToUpper(),
                email = email,
                normalized_email = email.ToUpper(),
                password = BCrypt.Net.BCrypt.HashPassword("Test123!"),
                first_name = "Test",
                last_name = "Korisnik",
                phonenumber = "0601234567",
                adresa = "Test adresa",
                type = user_type.Korisnik,
                is_deleted = isDeleted,
                is_active = true
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            _insertedUserIds.Add(user.ID);
            return user;
        }

        private async Task<Membership> CreateTestMembership()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var membership = new Membership
            {
                Name = $"Mesecna{uniqueTag}",
                DurationDays = 30,
                Price = 2000,
                Description = "Mesecna clanarina",
                IsActive = true,
                IsDeleted = false
            };
            _context.Memberships.Add(membership);
            await _context.SaveChangesAsync();
            _insertedMembershipIds.Add(membership.Id);
            return membership;
        }

        private async Task<UserMemberships> CreateTestUserMembership(
            int userId,
            int membershipId,
            DateTime startDate,
            DateTime endDate)
        {
            var userMembership = new UserMemberships
            {
                user_id = userId,
                membership_id = membershipId,
                start_date = startDate,
                end_date = endDate,
                payment_method = "Stripe",
                payment_status = "paid"
            };
            _context.UserMemberships.Add(userMembership);
            await _context.SaveChangesAsync();
            _insertedUserMembershipIds.Add(userMembership.ID);
            return userMembership;
        }

        // TS_U1
        [Fact]
        public async Task GetAllUsersAsync_ImaKorisnika_VracaListu()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await CreateTestUser($"korisnik1{uniqueTag}", $"korisnik1{uniqueTag}@test.com");
            await CreateTestUser($"korisnik2{uniqueTag}", $"korisnik2{uniqueTag}@test.com");

            var service = new UserService(_context, null!);
            var result = await service.GetAllUsersAsync();

            Assert.True(result.Count() >= 2);
        }

        // TS_U2
        [Fact]
        public async Task GetUsersByIdAsync_KorisnikPostoji_VracaKorisnika()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var user = await CreateTestUser($"testuser{uniqueTag}", $"test{uniqueTag}@test.com");

            var service = new UserService(_context, null!);
            var result = await service.GetUsersByIdAsync(user.ID);

            Assert.NotNull(result);
            Assert.Equal(user.username, result.username);
        }

        // TS_U3
        [Fact]
        public async Task GetUsersByIdAsync_KorisnikNePostoji_VracaNull()
        {
            var service = new UserService(_context, null!);
            var result = await service.GetUsersByIdAsync(-9999);
            Assert.Null(result);
        }

        // TS_U4
        [Fact]
        public async Task UpdateUserAsync_KorisnikPostoji_VracaTrue()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var user = await CreateTestUser($"testuser{uniqueTag}", $"test{uniqueTag}@test.com");

            var service = new UserService(_context, null!);
            var updateDto = new CreateUserDto
            {
                username = user.username,
                email = user.email,
                password = "Test123!",
                first_name = "Novo Ime",
                last_name = "Novo Prezime",
                phonenumber = "0609999999",
                adresa = "Nova adresa",
                type = "Korisnik"
            };

            var result = await service.UpdateUserAsync(user.ID, updateDto);

            Assert.True(result);
        }

        // TS_U5
        [Fact]
        public async Task UpdateUserAsync_KorisnikNePostoji_VracaFalse()
        {
            var service = new UserService(_context, null!);
            var updateDto = new CreateUserDto
            {
                username = "testuser",
                email = "test@test.com",
                password = "Test123!",
                first_name = "Ime",
                last_name = "Prezime",
                phonenumber = "0601234567",
                adresa = "adresa",
                type = "Korisnik"
            };

            var result = await service.UpdateUserAsync(-9999, updateDto);

            Assert.False(result);
        }

        // TS_U6
        [Fact]
        public async Task UpdateUserAsync_NakonAzuriranja_PodaciSuPromenjeni()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var user = await CreateTestUser($"testuser{uniqueTag}", $"test{uniqueTag}@test.com");

            var service = new UserService(_context, null!);
            var updateDto = new CreateUserDto
            {
                username = user.username,
                email = user.email,
                password = "Test123!",
                first_name = "Promenjeno",
                last_name = "Prezime",
                phonenumber = "0601234567",
                adresa = "adresa",
                type = "Korisnik"
            };

            await service.UpdateUserAsync(user.ID, updateDto);

            var updated = await _context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.ID == user.ID);
            Assert.Equal("Promenjeno", updated!.first_name);
        }

        // TS_U7
        [Fact]
        public async Task SoftDeleteUserAsync_KorisnikPostoji_VracaTrue()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var user = await CreateTestUser($"testuser{uniqueTag}", $"test{uniqueTag}@test.com");

            var service = new UserService(_context, null!);
            var result = await service.SoftDeleteUserAsync(user.ID, $"{user.username}-obrisi");

            Assert.True(result);
        }

        // TS_U8
        [Fact]
        public async Task SoftDeleteUserAsync_KorisnikNePostoji_VracaFalse()
        {
            var service = new UserService(_context, null!);
            var result = await service.SoftDeleteUserAsync(-9999, "nepostojeci-obrisi");
            Assert.False(result);
        }

        // TS_U9
        [Fact]
        public async Task SoftDeleteUserAsync_NakonBrisanja_KorisnikJeOznakenKaoObrisan()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var user = await CreateTestUser($"testuser{uniqueTag}", $"test{uniqueTag}@test.com");

            var service = new UserService(_context, null!);
            await service.SoftDeleteUserAsync(user.ID, $"{user.username}-obrisi");

            var updated = await _context.Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.ID == user.ID);
            Assert.True(updated!.is_deleted);
        }

        // TS_U10
        [Fact]
        public async Task GetAllUsersAsync_ObrisaniKorisnik_NijeUListi()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await CreateTestUser($"aktivan{uniqueTag}", $"aktivan{uniqueTag}@test.com", isDeleted: false);
            await CreateTestUser($"obrisan{uniqueTag}", $"obrisan{uniqueTag}@test.com", isDeleted: true);

            var service = new UserService(_context, null!);
            var result = await service.GetAllUsersAsync();

            // aktivni korisnik je vidljiv, obrisani nije
            var nasAktivan = result.Count(u => u.username.Contains(uniqueTag));
            Assert.Equal(1, nasAktivan);
        }

        [Fact]
        public async Task GetUsersByIdAsync_AktivnaProduzenaClanarina_VracaProduzeniKraj()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var user = await CreateTestUser($"testuser{uniqueTag}", $"test{uniqueTag}@test.com");
            var membership = await CreateTestMembership();
            var now = DateTime.UtcNow;

            await CreateTestUserMembership(user.ID, membership.Id, now.AddDays(-5), now.AddDays(25));
            await CreateTestUserMembership(user.ID, membership.Id, now.AddDays(25), now.AddDays(55));

            var service = new UserService(_context, null!);
            var result = await service.GetUsersByIdAsync(user.ID);

            Assert.NotNull(result?.userMembership);
            Assert.Equal(now.AddDays(55), result!.userMembership!.end_date, TimeSpan.FromSeconds(1));
        }

        [Fact]
        public async Task SoftDeleteUserAsync_PogresnaPotvrda_VracaFalse()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var created = await CreateTestUser($"testuser{uniqueTag}", $"test{uniqueTag}@test.com");

            var service = new UserService(_context, null!);
            var result = await service.SoftDeleteUserAsync(created.ID, "pogresno");

            var user = await _context.Users.IgnoreQueryFilters()
                .FirstAsync(u => u.ID == created.ID);
            Assert.False(result);
            Assert.False(user.is_deleted);
        }
    }
}
