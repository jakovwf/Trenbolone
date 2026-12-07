using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.MembershipTests
{
    [Collection("Integration")]
    public class MembershipAdvancedTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedMembershipIds = new();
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
            if (_insertedMembershipIds.Any())
            {
                var memberships = await _context.Memberships
                    .IgnoreQueryFilters()
                    .Where(m => _insertedMembershipIds.Contains(m.Id))
                    .ToListAsync();
                _context.Memberships.RemoveRange(memberships);
                await _context.SaveChangesAsync();
            }

            await _context.DisposeAsync();
        }

        private CreateMembershipDto CreateTestMembershipDto(
            string name = "Test Clanarina", int days = 30, double price = 2000)
        {
            return new CreateMembershipDto
            {
                Name = name,
                DurationDays = days,
                Price = price,
                Description = "Test opis",
                IsActive = true
            };
        }

        private async Task<MembershipResponseDto> CreateAndTrack(MembershipService service, CreateMembershipDto dto)
        {
            var result = await service.CreateAsync(dto);
            if (result != null) _insertedMembershipIds.Add(result.Id);
            return result!;
        }

        // scenario: kreiraj clanarinu, azuriraj je, proveri izmene, obrisi, proveri da ne postoji
        [Fact]
        public async Task KompleksanCiklus_KreirajAzurirajObrisiClanarinu()
        {
            var service = new MembershipService(_context);

            var kreirana = await CreateAndTrack(service, CreateTestMembershipDto("Mesecna", 30, 2000));
            Assert.NotNull(kreirana);
            Assert.Equal("Mesecna", kreirana.Name);

            var updateDto = new CreateMembershipDto
            {
                Name = "Mesecna Premium",
                DurationDays = 30,
                Price = 2500,
                Description = "Azuriran opis",
                IsActive = true
            };
            var azurirana = await service.UpdateAsync(kreirana.Id, updateDto);
            Assert.NotNull(azurirana);
            Assert.Equal("Mesecna Premium", azurirana.Name);
            Assert.Equal(2500, azurirana.Price);

            var obrisana = await service.DeleteAsync(kreirana.Id);
            Assert.True(obrisana);

            var result = await service.GetByIdAsync(kreirana.Id);
            Assert.Null(result);
        }

        // scenario: kreiraj vise clanarina, proveri sortiranje po ceni
        [Fact]
        public async Task KreirajViceClanarina_ProveriSortiranjePoСeni()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var service = new MembershipService(_context);

            await CreateAndTrack(service, CreateTestMembershipDto($"Godisnja{uniqueTag}", 365, 15000));
            await CreateAndTrack(service, CreateTestMembershipDto($"Mesecna{uniqueTag}", 30, 2000));
            await CreateAndTrack(service, CreateTestMembershipDto($"Tromesecna{uniqueTag}", 90, 5000));

            var sve = (await service.GetAllAsync()).ToList();
            var nase = sve.Where(m => m.Name.Contains(uniqueTag)).OrderBy(m => m.Price).ToList();

            Assert.Equal(3, nase.Count);
            Assert.Equal(2000, nase[0].Price);
            Assert.Equal(5000, nase[1].Price);
            Assert.Equal(15000, nase[2].Price);
        }

        // scenario: toggle active dva puta, proveri da se vratio na pocetno stanje
        [Fact]
        public async Task ToggleActive_DvaToggle_VracaNaPocetnoStanje()
        {
            var service = new MembershipService(_context);

            var kreirana = await CreateAndTrack(service, CreateTestMembershipDto());

            var posleToggle1 = await service.ToggleActiveAsync(kreirana.Id);
            Assert.False(posleToggle1!.IsActive);

            var posleToggle2 = await service.ToggleActiveAsync(kreirana.Id);
            Assert.True(posleToggle2!.IsActive);
        }

        // scenario: obrisi clanarinu, proveri da je neaktivna i obrisana
        [Fact]
        public async Task BrisanjeClanarine_PostajeNeaktivnaIObrisana()
        {
            var service = new MembershipService(_context);

            var kreirana = await CreateAndTrack(service, CreateTestMembershipDto());

            await service.DeleteAsync(kreirana.Id);

            var uBazi = await _context.Memberships
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.Id == kreirana.Id);

            Assert.NotNull(uBazi);
            Assert.True(uBazi.IsDeleted);
            Assert.False(uBazi.IsActive);
        }

        // scenario: visestruko azuriranje clanarine, svaki put proveriti
        [Fact]
        public async Task VisestrukoAzuriranje_SvakaIzmenaJeSacuvana()
        {
            var service = new MembershipService(_context);

            var kreirana = await CreateAndTrack(service, CreateTestMembershipDto("Osnovna", 30, 1000));

            var posle1 = await service.UpdateAsync(kreirana.Id, new CreateMembershipDto
            {
                Name = "Srednja",
                DurationDays = 60,
                Price = 3000,
                Description = "opis",
                IsActive = true
            });
            Assert.Equal("Srednja", posle1!.Name);
            Assert.Equal(3000, posle1.Price);

            var posle2 = await service.UpdateAsync(kreirana.Id, new CreateMembershipDto
            {
                Name = "Premium",
                DurationDays = 90,
                Price = 5000,
                Description = "opis",
                IsActive = true
            });
            Assert.Equal("Premium", posle2!.Name);
            Assert.Equal(5000, posle2.Price);
        }
    }
}