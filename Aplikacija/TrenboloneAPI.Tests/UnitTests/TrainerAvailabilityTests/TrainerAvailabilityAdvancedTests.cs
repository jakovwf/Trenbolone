using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.TrainerAvailabilityTests
{
    [Collection("Integration")]
    public class TrainerAvailabilityAdvancedTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedUserIds = new();
        private readonly List<int> _insertedProfileIds = new();
        private readonly List<int> _insertedAvailabilityIds = new();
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
            if (_insertedAvailabilityIds.Any())
            {
                var availabilities = await _context.TrainerAvailabilities
                    .IgnoreQueryFilters()
                    .Where(a => _insertedAvailabilityIds.Contains(a.ID))
                    .ToListAsync();
                _context.TrainerAvailabilities.RemoveRange(availabilities);
                await _context.SaveChangesAsync();
            }

            if (_insertedProfileIds.Any())
            {
                var profiles = await _context.TrainerProfiles
                    .IgnoreQueryFilters()
                    .Where(p => _insertedProfileIds.Contains(p.ID))
                    .ToListAsync();
                _context.TrainerProfiles.RemoveRange(profiles);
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
                username = $"trener{uniqueTag}",
                normalized_username = $"trener{uniqueTag}".ToUpper(),
                email = $"trener{uniqueTag}@test.com",
                normalized_email = $"trener{uniqueTag}@test.com".ToUpper(),
                password = BCrypt.Net.BCrypt.HashPassword("Test123!"),
                first_name = "Test",
                last_name = "Trener",
                phonenumber = "0601234567",
                adresa = "Test adresa",
                type = user_type.Trener,
                is_active = true,
                is_deleted = false
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            _insertedUserIds.Add(user.ID);
            return user;
        }

        private async Task<TrainerProfiles> CreateTestProfile(User user)
        {
            var profile = new TrainerProfiles
            {
                user_id = user.ID,
                user = user,
                bio = "Bio trenera",
                is_online = true,
                is_deleted = false,
                Specializations = new List<string> { "Kardio" },
                Certifications = new List<string> { "ACE" }
            };
            _context.TrainerProfiles.Add(profile);
            await _context.SaveChangesAsync();
            _insertedProfileIds.Add(profile.ID);
            return profile;
        }

        private async Task<TrainerAvailabilityResponseDto> CreateAndTrack(
            TrainerAvailabilityService service, int profileId, int hoursFromNow = 1)
        {
            var result = await service.CreateAsync(new CreateTrainerAvailabilityDto
            {
                TrainerProfileId = profileId,
                StartTime = DateTime.UtcNow.AddHours(hoursFromNow),
                EndTime = DateTime.UtcNow.AddHours(hoursFromNow + 1)
            });
            if (result != null) _insertedAvailabilityIds.Add(result.Id);
            return result!;
        }

        // scenario: kreiraj termin, dohvati ga, obrisi, proveri da ne postoji
        [Fact]
        public async Task KreirajTermin_DohvatiGa_ObrisiProveri()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);
            var service = new TrainerAvailabilityService(_context);

            var kreiran = await CreateAndTrack(service, profile.ID);
            Assert.NotNull(kreiran);
            Assert.True(kreiran.IsAvailable);

            var dohvacen = await service.GetByIdAsync(kreiran.Id);
            Assert.NotNull(dohvacen);

            await service.DeleteAsync(kreiran.Id);

            var obrisan = await service.GetByIdAsync(kreiran.Id);
            Assert.Null(obrisan);
        }

        // scenario: kreiraj vise termina za trenera, dohvati sve, obrisi jedan, proveri
        [Fact]
        public async Task KreirajViseTermina_DohvatiSve_ObrisJedanProveri()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);
            var service = new TrainerAvailabilityService(_context);

            var termin1 = await CreateAndTrack(service, profile.ID, 1);
            var termin2 = await CreateAndTrack(service, profile.ID, 3);
            var termin3 = await CreateAndTrack(service, profile.ID, 5);

            var svi = await service.GetByTrainerIdAsync(profile.ID);
            Assert.Equal(3, svi.Count());

            await service.DeleteAsync(termin2.Id);

            var posle = await service.GetByTrainerIdAsync(profile.ID);
            Assert.Equal(2, posle.Count());
        }

        // scenario: kreiraj termin za nepostojeceg trenera vraca null
        [Fact]
        public async Task KreirajTermin_NepostojeciTrener_VracaNull()
        {
            var service = new TrainerAvailabilityService(_context);

            var rezultat = await service.CreateAsync(new CreateTrainerAvailabilityDto
            {
                TrainerProfileId = -9999,
                StartTime = DateTime.UtcNow.AddHours(1),
                EndTime = DateTime.UtcNow.AddHours(2)
            });

            Assert.Null(rezultat);
        }

        // scenario: dva trenera imaju termine, svaki vidi samo svoje
        [Fact]
        public async Task DvaTrenera_SvakiVidiSamoSvojeTermine()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            var profile1 = await CreateTestProfile(user1);
            var profile2 = await CreateTestProfile(user2);
            var service = new TrainerAvailabilityService(_context);

            await CreateAndTrack(service, profile1.ID, 1);
            await CreateAndTrack(service, profile1.ID, 3);
            await CreateAndTrack(service, profile2.ID, 5);

            var terminiTrener1 = await service.GetByTrainerIdAsync(profile1.ID);
            Assert.Equal(2, terminiTrener1.Count());

            var terminiTrener2 = await service.GetByTrainerIdAsync(profile2.ID);
            Assert.Single(terminiTrener2);
        }

        // scenario: obrisan termin nije vidljiv ali fizicki postoji u bazi
        [Fact]
        public async Task ObrisanTermin_NijeVidljiv_AliFizickiPostojiUBazi()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);
            var service = new TrainerAvailabilityService(_context);

            var kreiran = await CreateAndTrack(service, profile.ID);

            await service.DeleteAsync(kreiran.Id);

            var obrisan = await service.GetByIdAsync(kreiran.Id);
            Assert.Null(obrisan);

            var uBazi = await _context.TrainerAvailabilities
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(a => a.ID == kreiran.Id);
            Assert.NotNull(uBazi);
            Assert.True(uBazi.is_deleted);
        }
    }
}