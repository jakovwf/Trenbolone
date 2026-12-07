using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.FaultReportTests
{
    [Collection("Integration")]
    public class FaultReportServiceUnitTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedUserIds = new();
        private readonly List<int> _insertedFaultReportIds = new();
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
            if (_insertedFaultReportIds.Any())
            {
                var reports = await _context.FaultReports
                    .IgnoreQueryFilters()
                    .Where(f => _insertedFaultReportIds.Contains(f.ID))
                    .ToListAsync();
                _context.FaultReports.RemoveRange(reports);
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
                type = user_type.Radnik,
                is_active = true,
                is_deleted = false
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            _insertedUserIds.Add(user.ID);
            return user;
        }

        private async Task<FaultReports> CreateTestFaultReport(User user, string title = "Pokvarena sprava")
        {
            var report = new FaultReports
            {
                reported_by = user,
                fault_tittle = title,
                description = "opis kvara",
                location = "Sala A",
                fault_status = FaultStatus.Pending,
                admin_notified = false,
                is_fixed = false,
                reported_at = DateTime.UtcNow
            };
            _context.FaultReports.Add(report);
            await _context.SaveChangesAsync();
            _insertedFaultReportIds.Add(report.ID);
            return report;
        }

        private CreateFaultReportsDto CreateTestFaultDto(
            string title = "Pokvarena sprava",
            string location = "Sala A")
        {
            return new CreateFaultReportsDto
            {
                FaultTitle = title,
                Description = "opis kvara na spravi",
                Location = location,
                ImageUrl = null
            };
        }

        // TS_FR1
        [Fact]
        public async Task GetAllAsync_ImaPrijava_VracaListu()
        {
            var user = await CreateTestUser();
            await CreateTestFaultReport(user, "Kvar 1");
            await CreateTestFaultReport(user, "Kvar 2");

            var service = new FaultReportService(_context, null!);
            var result = await service.GetAllAsync();

            Assert.True(result.Count() >= 2);
        }

        // TS_FR2
        [Fact]
        public async Task GetByIdAsync_PrijavaPostoji_VracaPrijavu()
        {
            var user = await CreateTestUser();
            var report = await CreateTestFaultReport(user, "Pokvarena sprava");

            var service = new FaultReportService(_context, null!);
            var result = await service.GetByIdAsync(report.ID);

            Assert.NotNull(result);
            Assert.Equal("Pokvarena sprava", result.FaultTitle);
        }

        // TS_FR3
        [Fact]
        public async Task GetByIdAsync_PrijavaNePostoji_VracaNull()
        {
            var service = new FaultReportService(_context, null!);
            var result = await service.GetByIdAsync(-9999);
            Assert.Null(result);
        }

        // TS_FR4
        [Fact]
        public async Task CreateAsync_ValidniPodaci_KreiraPrijavu()
        {
            var user = await CreateTestUser();

            var service = new FaultReportService(_context, null!);
            var result = await service.CreateAsync(CreateTestFaultDto("Pokvareni teg"), user.ID, user.ID, null);

            if (result != null) _insertedFaultReportIds.Add(result.Id);

            Assert.NotNull(result);
            Assert.Equal("Pokvareni teg", result.FaultTitle);
            Assert.Equal(FaultStatus.Pending, result.FaultStatus);
        }

        // TS_FR5
        [Fact]
        public async Task CreateAsync_NepostojeciKorisnik_BacaGresku()
        {
            var service = new FaultReportService(_context, null!);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.CreateAsync(CreateTestFaultDto(), -9999, 1, null));
        }

        // TS_FR6
        [Fact]
        public async Task UpdateStatusAsync_PrijavaPostoji_MenjaStatusNaUnderReview()
        {
            var user = await CreateTestUser();
            var report = await CreateTestFaultReport(user);

            var service = new FaultReportService(_context, null!);
            var result = await service.UpdateStatusAsync(report.ID, FaultStatus.Under_Review, "Pregledamo kvar");

            Assert.NotNull(result);
            Assert.Equal(FaultStatus.Under_Review, result.FaultStatus);
            Assert.Equal("Pregledamo kvar", result.WorkerNote);
        }

        // TS_FR7
        [Fact]
        public async Task UpdateStatusAsync_StatusFixed_PostavljaIsFixedIFixedAt()
        {
            var user = await CreateTestUser();
            var report = await CreateTestFaultReport(user);

            var service = new FaultReportService(_context, null!);

            await service.UpdateStatusAsync(report.ID, FaultStatus.Under_Review, "Pregledamo");
            await service.UpdateStatusAsync(report.ID, FaultStatus.Confirmed, "Potvrdjeno");
            var result = await service.UpdateStatusAsync(report.ID, FaultStatus.Fixed, "Popravljeno");

            Assert.True(result!.IsFixed);
            Assert.NotNull(result.FixedAt);
        }

        // TS_FR8
        [Fact]
        public async Task UpdateStatusAsync_PrijavaNePostoji_VracaNull()
        {
            var service = new FaultReportService(_context, null!);
            var result = await service.UpdateStatusAsync(-9999, FaultStatus.Fixed, null);
            Assert.Null(result);
        }

        // TS_FR9
        [Fact]
        public async Task DeleteAsync_PrijavaPostoji_VracaTrue()
        {
            var user = await CreateTestUser();
            var report = await CreateTestFaultReport(user, "Kvar za brisanje");

            var service = new FaultReportService(_context, null!);
            var result = await service.DeleteAsync(report.ID, user.ID);

            Assert.True(result);
        }

        // TS_FR10
        [Fact]
        public async Task DeleteAsync_PrijavaNePostoji_VracaFalse()
        {
            var user = await CreateTestUser();
            var service = new FaultReportService(_context, null!);
            var result = await service.DeleteAsync(-9999, user.ID);
            Assert.False(result);
        }

        // TS_FR11
        [Fact]
        public async Task DeleteAsync_NakonBrisanja_PrijavaJeObrisana()
        {
            var user = await CreateTestUser();
            var report = await CreateTestFaultReport(user);

            var service = new FaultReportService(_context, null!);
            await service.DeleteAsync(report.ID, user.ID);

            var updated = await _context.FaultReports
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(f => f.ID == report.ID);
            Assert.NotNull(updated);
            Assert.True(updated.is_deleted);
        }

        // TS_FR12
        [Fact]
        public async Task GetByUserIdAsync_KorisnikImaPrijave_VracaPrijave()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();

            await CreateTestFaultReport(user1, "Kvar 1");
            await CreateTestFaultReport(user1, "Kvar 2");
            await CreateTestFaultReport(user2, "Kvar 3");

            var service = new FaultReportService(_context, null!);
            var result = await service.GetByUserIdAsync(user1.ID);

            Assert.Equal(2, result.Count());
        }
    }
}