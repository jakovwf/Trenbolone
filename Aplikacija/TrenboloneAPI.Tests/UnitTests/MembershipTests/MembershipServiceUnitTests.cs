using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.MembershipTests
{
    [Collection("Integration")]
    public class MembershipServiceUnitTests : IAsyncLifetime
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

        private async Task<Membership> CreateTestMembership(string name = "Mesecna",
            int days = 30, double price = 2000, bool isActive = true)
        {
            var membership = new Membership
            {
                Name = name,
                DurationDays = days,
                Price = price,
                Description = "Test opis clanarine",
                IsActive = isActive,
                IsDeleted = false
            };
            _context.Memberships.Add(membership);
            await _context.SaveChangesAsync();
            _insertedMembershipIds.Add(membership.Id);
            return membership;
        }

        private CreateMembershipDto CreateTestMembershipDto(
            string name = "Mesecna", int days = 30, double price = 2000)
        {
            return new CreateMembershipDto
            {
                Name = name,
                DurationDays = days,
                Price = price,
                Description = "Test opis clanarine",
                IsActive = true
            };
        }

        // TS_M1
        [Fact]
        public async Task GetAllAsync_ImaClanarina_VracaListu()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await CreateTestMembership($"Mesecna{uniqueTag}");
            await CreateTestMembership($"Godisnja{uniqueTag}");

            var service = new MembershipService(_context);
            var result = await service.GetAllAsync();

            Assert.True(result.Count() >= 2);
        }

        // TS_M2
        [Fact]
        public async Task GetByIdAsync_ClanarinaPostoji_VracaClanarinu()
        {
            var membership = await CreateTestMembership("Mesecna");

            var service = new MembershipService(_context);
            var result = await service.GetByIdAsync(membership.Id);

            Assert.NotNull(result);
            Assert.Equal("Mesecna", result.Name);
        }

        // TS_M3
        [Fact]
        public async Task GetByIdAsync_ClanarinaNePostoji_VracaNull()
        {
            var service = new MembershipService(_context);
            var result = await service.GetByIdAsync(-9999);
            Assert.Null(result);
        }

        // TS_M4
        [Fact]
        public async Task CreateAsync_ValidniPodaci_KreiraClararinu()
        {
            var service = new MembershipService(_context);
            var result = await service.CreateAsync(CreateTestMembershipDto("Tromesecna", 90, 5000));

            if (result != null) _insertedMembershipIds.Add(result.Id);

            Assert.NotNull(result);
            Assert.Equal("Tromesecna", result.Name);
            Assert.Equal(90, result.DurationDays);
            Assert.Equal(5000, result.Price);
        }

        // TS_M5
        [Fact]
        public async Task UpdateAsync_ClanarinaPostoji_AzuriraPodatke()
        {
            var membership = await CreateTestMembership("Staro ime");

            var service = new MembershipService(_context);
            var dto = new CreateMembershipDto
            {
                Name = "Novo ime",
                DurationDays = 60,
                Price = 3500,
                Description = "novi opis",
                IsActive = true
            };

            var result = await service.UpdateAsync(membership.Id, dto);

            Assert.NotNull(result);
            Assert.Equal("Novo ime", result.Name);
            Assert.Equal(3500, result.Price);
        }

        // TS_M6
        [Fact]
        public async Task UpdateAsync_ClanarinaNePostoji_VracaNull()
        {
            var service = new MembershipService(_context);
            var result = await service.UpdateAsync(-9999, CreateTestMembershipDto());
            Assert.Null(result);
        }

        // TS_M7
        [Fact]
        public async Task DeleteAsync_ClanarinaPostoji_VracaTrue()
        {
            var membership = await CreateTestMembership("Za brisanje");

            var service = new MembershipService(_context);
            var result = await service.DeleteAsync(membership.Id);

            Assert.True(result);
        }

        // TS_M8
        [Fact]
        public async Task DeleteAsync_ClanarinaNePostoji_VracaFalse()
        {
            var service = new MembershipService(_context);
            var result = await service.DeleteAsync(-9999);
            Assert.False(result);
        }

        // TS_M9
        [Fact]
        public async Task DeleteAsync_NakonBrisanja_ClanarinaJeObrisanaINeaktivna()
        {
            var membership = await CreateTestMembership("Test");

            var service = new MembershipService(_context);
            await service.DeleteAsync(membership.Id);

            var updated = await _context.Memberships
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.Id == membership.Id);

            Assert.True(updated!.IsDeleted);
            Assert.False(updated.IsActive);
        }

        // TS_M10
        [Fact]
        public async Task ToggleActiveAsync_AktivnaClanarina_PostajeNeaktivna()
        {
            var membership = await CreateTestMembership("Test", isActive: true);

            var service = new MembershipService(_context);
            var result = await service.ToggleActiveAsync(membership.Id);

            Assert.NotNull(result);
            Assert.False(result.IsActive);
        }

        // TS_M11
        [Fact]
        public async Task ToggleActiveAsync_NeaktivnaClanarina_PostajeAktivna()
        {
            var membership = await CreateTestMembership("Test", isActive: false);

            var service = new MembershipService(_context);
            var result = await service.ToggleActiveAsync(membership.Id);

            Assert.NotNull(result);
            Assert.True(result.IsActive);
        }

        // TS_M12
        [Fact]
        public async Task ToggleActiveAsync_ClanarinaNePostoji_VracaNull()
        {
            var service = new MembershipService(_context);
            var result = await service.ToggleActiveAsync(-9999);
            Assert.Null(result);
        }
    }
}