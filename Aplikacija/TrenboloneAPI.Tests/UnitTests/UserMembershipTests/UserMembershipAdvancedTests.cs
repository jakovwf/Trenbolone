using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.UserMembershipTests
{
    [Collection("Integration")]
    public class UserMembershipAdvancedTests : IAsyncLifetime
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

        private async Task<UserMembershipResponseDto> CreateAndTrack(
            UserMembershipService service, CreateUserMembershipDto dto)
        {
            var result = await service.CreateAsync(dto);
            if (result != null) _insertedUserMembershipIds.Add(result.Id);
            return result!;
        }

        // scenario: kreiraj clanarinu, proveri da je aktivna, proveri datum isteka
        [Fact]
        public async Task KreirajClanarinu_ProveriAktivnost_ProveriDatumIsteka()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership(30, 2000);
            var service = new UserMembershipService(_context);

            var pre = DateTime.UtcNow;
            var kreirana = await CreateAndTrack(service, new CreateUserMembershipDto
            {
                UserId = user.ID,
                MembershipId = membership.Id
            });
            var posle = DateTime.UtcNow;

            Assert.NotNull(kreirana);

            var aktivna = await service.IsMembershipValidAsync(user.ID);
            Assert.True(aktivna);

            Assert.True(kreirana.EndDate >= pre.AddDays(30).AddSeconds(-5));
            Assert.True(kreirana.EndDate <= posle.AddDays(30).AddSeconds(5));
        }

        // scenario: kreiraj clanarinu za vise korisnika, svaki ima svoju
        [Fact]
        public async Task KreirajClanarineZaViseKorisnika_SvakiImaVoju()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            var membership = await CreateTestMembership(30, 2000);
            var service = new UserMembershipService(_context);

            await CreateAndTrack(service, new CreateUserMembershipDto
            {
                UserId = user1.ID,
                MembershipId = membership.Id
            });
            await CreateAndTrack(service, new CreateUserMembershipDto
            {
                UserId = user2.ID,
                MembershipId = membership.Id
            });

            Assert.True(await service.IsMembershipValidAsync(user1.ID));
            Assert.True(await service.IsMembershipValidAsync(user2.ID));

            var sve = await service.GetAllAsync();
            var nasih = sve.Count(um =>
                um.UserId == user1.ID || um.UserId == user2.ID);
            Assert.Equal(2, nasih);
        }

        // scenario: korisnik bez clanarine nema aktivnu clanarinu
        [Fact]
        public async Task KorisnikBezClanarine_NemaAktivnuClanarinu()
        {
            var user = await CreateTestUser();
            var service = new UserMembershipService(_context);

            var aktivan = await service.IsMembershipValidAsync(user.ID);
            Assert.False(aktivan);

            var aktivnaClanarina = await service.GetActiveByUseridAsync(user.ID);
            Assert.Null(aktivnaClanarina);
        }

        // scenario: istekla clanarina nije aktivna
        [Fact]
        public async Task IsteklaClanarina_NijeAktivna()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership(30, 2000);

            var userMembership = new UserMemberships
            {
                user_id = user.ID,
                membership_id = membership.Id,
                start_date = DateTime.UtcNow.AddDays(-60),
                end_date = DateTime.UtcNow.AddDays(-30),
                payment_status = "paid"
            };
            _context.UserMemberships.Add(userMembership);
            await _context.SaveChangesAsync();
            _insertedUserMembershipIds.Add(userMembership.ID);

            var service = new UserMembershipService(_context);

            var aktivan = await service.IsMembershipValidAsync(user.ID);
            Assert.False(aktivan);

            var aktivnaClanarina = await service.GetActiveByUseridAsync(user.ID);
            Assert.Null(aktivnaClanarina);
        }

        // scenario: kreiraj clanarinu sa nepostojecom vrstom baca gresku
        [Fact]
        public async Task KreirajClanarinu_NepostojecaVrsta_BacaGresku()
        {
            var user = await CreateTestUser();
            var service = new UserMembershipService(_context);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.CreateAsync(new CreateUserMembershipDto
                {
                    UserId = user.ID,
                    MembershipId = -9999
                }));
        }

        // scenario: dohvati clanarinu po id-u, proveri sve podatke
        [Fact]
        public async Task DohvatiClanarinu_PoId_ProveriSvePodatke()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership(30, 2000);
            var service = new UserMembershipService(_context);

            var kreirana = await CreateAndTrack(service, new CreateUserMembershipDto
            {
                UserId = user.ID,
                MembershipId = membership.Id
            });

            var dohvacena = await service.GetByIdAsync(kreirana.Id);

            Assert.NotNull(dohvacena);
            Assert.Equal(user.ID, dohvacena.UserId);
            Assert.Equal(membership.Id, dohvacena.MembershipId);
        }
    }
}
