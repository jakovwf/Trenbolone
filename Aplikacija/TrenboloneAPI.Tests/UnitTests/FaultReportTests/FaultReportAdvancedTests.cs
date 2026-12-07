using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.FaultReportTests
{
    [Collection("Integration")]
    public class FaultReportAdvancedTests : IAsyncLifetime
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
                username = $"radnik{uniqueTag}",
                normalized_username = $"radnik{uniqueTag}".ToUpper(),
                email = $"radnik{uniqueTag}@test.com",
                normalized_email = $"radnik{uniqueTag}@test.com".ToUpper(),
                password = BCrypt.Net.BCrypt.HashPassword("Test123!"),
                first_name = "Test",
                last_name = "Radnik",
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

        private CreateFaultReportsDto CreateTestFaultDto(string title = "Pokvarena sprava")
        {
            return new CreateFaultReportsDto
            {
                FaultTitle = title,
                Description = "Opis kvara",
                Location = "Sala A",
                ImageUrl = null
            };
        }

        private async Task<FaultReportsResponseDto> CreateAndTrack(
            FaultReportService service, CreateFaultReportsDto dto, int userId)
        {
            var result = await service.CreateAsync(dto, userId, userId, null);
            if (result != null) _insertedFaultReportIds.Add(result.Id);
            return result!;
        }

        // scenario: kreiraj prijavu, menjaj status kroz sve faze, proveri svaku
        [Fact]
        public async Task KompleksanCiklus_MenjanjeStatusaKrozSveFaze()
        {
            var user = await CreateTestUser();
            var service = new FaultReportService(_context, null!);

            var kreirana = await CreateAndTrack(service, CreateTestFaultDto("Pokvareni teg"), user.ID);
            Assert.Equal(FaultStatus.Pending, kreirana.FaultStatus);

            var underReview = await service.UpdateStatusAsync(
                kreirana.Id, FaultStatus.Under_Review, "Pregledavamo kvar");
            Assert.Equal(FaultStatus.Under_Review, underReview!.FaultStatus);
            Assert.Equal("Pregledavamo kvar", underReview.WorkerNote);

            var confirmed = await service.UpdateStatusAsync(
                kreirana.Id, FaultStatus.Confirmed, "Kvar potvrdjn");
            Assert.Equal(FaultStatus.Confirmed, confirmed!.FaultStatus);

            var fixed_ = await service.UpdateStatusAsync(
                kreirana.Id, FaultStatus.Fixed, "Kvar popravljen");
            Assert.Equal(FaultStatus.Fixed, fixed_!.FaultStatus);
            Assert.True(fixed_.IsFixed);
            Assert.NotNull(fixed_.FixedAt);
        }

        // scenario: kreiraj vise prijava, dohvati po korisniku, obrisi jednu, proveri
        [Fact]
        public async Task VisePrijava_DohvatiPoKorisniku_ObrisJednuProveri()
        {
            var user = await CreateTestUser();
            var service = new FaultReportService(_context, null!);

            var prijava1 = await CreateAndTrack(service, CreateTestFaultDto("Kvar 1"), user.ID);
            var prijava2 = await CreateAndTrack(service, CreateTestFaultDto("Kvar 2"), user.ID);
            var prijava3 = await CreateAndTrack(service, CreateTestFaultDto("Kvar 3"), user.ID);

            var sve = await service.GetByUserIdAsync(user.ID);
            Assert.Equal(3, sve.Count());

            await service.DeleteAsync(prijava2.Id, user.ID);

            var posle = await service.GetByUserIdAsync(user.ID);
            Assert.Equal(2, posle.Count());
            Assert.DoesNotContain(posle, p => p.Id == prijava2.Id);
        }

        // scenario: kreiranje prijave sa nepostojecim korisnikom baca gresku
        [Fact]
        public async Task KreiranjePrijave_NepostojeciKorisnik_BacaGresku()
        {
            var service = new FaultReportService(_context, null!);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.CreateAsync(CreateTestFaultDto(), -9999, 1, null));
        }

        // scenario: nakon brisanja prijava ne postoji u bazi
        [Fact]
        public async Task BrisanjePrijave_NakonBrisanja_NijeUBazi()
        {
            var user = await CreateTestUser();
            var service = new FaultReportService(_context, null!);

            var kreirana = await CreateAndTrack(service, CreateTestFaultDto(), user.ID);

            await service.DeleteAsync(kreirana.Id, user.ID);

            var uBazi = await _context.FaultReports
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(f => f.ID == kreirana.Id);
            Assert.NotNull(uBazi);
            Assert.True(uBazi.is_deleted);
        }

        // scenario: vise korisnika prijavljuju kvarove, svaki vidi samo svoje
        [Fact]
        public async Task VisKorisnika_SvakiVidiSamoPrijaveSvoje()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            var service = new FaultReportService(_context, null!);

            await CreateAndTrack(service, CreateTestFaultDto("Kvar A"), user1.ID);
            await CreateAndTrack(service, CreateTestFaultDto("Kvar B"), user1.ID);
            await CreateAndTrack(service, CreateTestFaultDto("Kvar C"), user2.ID);

            var prijavUser1 = await service.GetByUserIdAsync(user1.ID);
            Assert.Equal(2, prijavUser1.Count());

            var prijavUser2 = await service.GetByUserIdAsync(user2.ID);
            Assert.Single(prijavUser2);
        }

        // scenario: azuriranje napomene radnika bez promene statusa
        [Fact]
        public async Task AzuriranjeNapomene_BezPromeneStatusa_NapomenaJeSacuvana()
        {
            var user = await CreateTestUser();
            var service = new FaultReportService(_context, null!);

            var kreirana = await CreateAndTrack(service, CreateTestFaultDto(), user.ID);

            var azurirana = await service.UpdateStatusAsync(
                kreirana.Id, FaultStatus.Pending, "Ovo je napomena radnika");

            Assert.Equal(FaultStatus.Pending, azurirana!.FaultStatus);
            Assert.Equal("Ovo je napomena radnika", azurirana.WorkerNote);
        }
    }
}