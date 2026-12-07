using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.UserTests
{
    [Collection("Integration")]
    public class UserAdvancedTests : IAsyncLifetime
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
                var users = await _context.Users
                    .IgnoreQueryFilters()
                    .Where(u => _insertedUserIds.Contains(u.ID))
                    .ToListAsync();
                _context.Users.RemoveRange(users);
                await _context.SaveChangesAsync();
            }

            await _context.DisposeAsync();
        }

        private async Task<User> CreateTestUser(string username = "testuser")
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var user = new User
            {
                username = $"{username}_{uniqueTag}",
                normalized_username = $"{username}_{uniqueTag}".ToUpper(),
                email = $"{username}_{uniqueTag}@test.com",
                normalized_email = $"{username}_{uniqueTag}@test.com".ToUpper(),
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

        // scenario: kreiraj korisnika, azuriraj podatke, proveri izmene, obrisi, proveri u bazi
        [Fact]
        public async Task KompleksanCiklus_KreirajAzurirajObrisiKorisnika()
        {
            var user = await CreateTestUser("korisnik1");
            var service = new UserService(_context, null!);

            var korisnik = await service.GetUsersByIdAsync(user.ID);
            Assert.NotNull(korisnik);
            Assert.Equal(user.username, korisnik.username);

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
            await service.UpdateUserAsync(user.ID, updateDto);

            var azuriran = await _context.Users
                .IgnoreQueryFilters()
                .FirstAsync(u => u.ID == user.ID);
            Assert.Equal("Novo Ime", azuriran.first_name);
            Assert.Equal("Nova adresa", azuriran.adresa);

            await service.SoftDeleteUserAsync(user.ID, $"{user.username}-obrisi");

            var uBazi = await _context.Users
                .IgnoreQueryFilters()
                .FirstAsync(u => u.ID == user.ID);
            Assert.True(uBazi.is_deleted);
        }

        // scenario: kreiraj vise korisnika, dohvati sve, obrisi jednog, proveri listu
        [Fact]
        public async Task VisKorisnika_DohvatiSveObrisJednogProveriListu()
        {
            var user1 = await CreateTestUser("korisnik1");
            var user2 = await CreateTestUser("korisnik2");
            var user3 = await CreateTestUser("korisnik3");

            var service = new UserService(_context, null!);

            var svi = await service.GetAllUsersAsync();
            var nasih = svi.Count(u =>
                u.username == user1.username ||
                u.username == user2.username ||
                u.username == user3.username);
            Assert.Equal(3, nasih);

            await service.SoftDeleteUserAsync(user2.ID, $"{user2.username}-obrisi");

            var posle = await service.GetAllUsersAsync();
            var nasihPosle = posle.Count(u =>
                u.username == user1.username ||
                u.username == user2.username ||
                u.username == user3.username);
            Assert.Equal(2, nasihPosle);
            Assert.DoesNotContain(posle, u => u.username == user2.username);
        }

        // scenario: visestruko azuriranje istog korisnika, svaki put proveriti
        [Fact]
        public async Task VisestrukoAzuriranje_SvakaIzmenaJeSacuvana()
        {
            var user = await CreateTestUser("korisnik1");
            var service = new UserService(_context, null!);

            await service.UpdateUserAsync(user.ID, new CreateUserDto
            {
                username = user.username,
                email = user.email,
                password = "Test123!",
                first_name = "Ime1",
                last_name = "Prezime1",
                phonenumber = "0601111111",
                adresa = "Adresa1",
                type = "Korisnik"
            });

            var posle1 = await _context.Users.IgnoreQueryFilters()
                .FirstAsync(u => u.ID == user.ID);
            Assert.Equal("Ime1", posle1.first_name);

            await service.UpdateUserAsync(user.ID, new CreateUserDto
            {
                username = user.username,
                email = user.email,
                password = "Test123!",
                first_name = "Ime2",
                last_name = "Prezime2",
                phonenumber = "0602222222",
                adresa = "Adresa2",
                type = "Korisnik"
            });

            var posle2 = await _context.Users.IgnoreQueryFilters()
                .FirstAsync(u => u.ID == user.ID);
            Assert.Equal("Ime2", posle2.first_name);
            Assert.Equal("+381 60 222 2222", posle2.phonenumber);
        }

        // scenario: obrisani korisnik je oznacen kao obrisan u bazi
        [Fact]
        public async Task ObrisanKorisnik_OznakenJeKaoObrisanUBazi()
        {
            var user = await CreateTestUser("korisnik1");
            var service = new UserService(_context, null!);

            await service.SoftDeleteUserAsync(user.ID, $"{user.username}-obrisi");

            var uBazi = await _context.Users
                .IgnoreQueryFilters()
                .FirstAsync(u => u.ID == user.ID);
            Assert.True(uBazi.is_deleted);
        }

        // scenario: dohvatanje korisnika po id-u koji ne postoji vraca null
        [Fact]
        public async Task DohvatanjePoBrojuKojiNePostoji_UvekVracaNull()
        {
            var service = new UserService(_context, null!);

            Assert.Null(await service.GetUsersByIdAsync(-9999));
            Assert.Null(await service.GetUsersByIdAsync(0));
            Assert.Null(await service.GetUsersByIdAsync(-1));
        }
    }
}
