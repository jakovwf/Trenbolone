using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.TrainerAvailabilityTests
{
    [Collection("Integration")]
    public class TrainerAvailabilityServiceUnitTests : IAsyncLifetime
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
                first_name = "Marko",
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

        private async Task<TrainerAvailabilities> CreateTestAvailability(
            TrainerProfiles profile, bool isDeleted = false)
        {
            var availability = new TrainerAvailabilities
            {
                trainerProfileID = profile.ID,
                trainerProfile = profile,
                start_time = DateTime.UtcNow.AddHours(1),
                end_time = DateTime.UtcNow.AddHours(2),
                is_available = true,
                is_deleted = isDeleted
            };
            _context.TrainerAvailabilities.Add(availability);
            await _context.SaveChangesAsync();
            _insertedAvailabilityIds.Add(availability.ID);
            return availability;
        }

        // TS_TA1
        [Fact]
        public async Task GetAllAsync_ImaTermina_VracaListu()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);
            await CreateTestAvailability(profile);
            await CreateTestAvailability(profile);

            var service = new TrainerAvailabilityService(_context);
            var result = await service.GetAllAsync();

            Assert.True(result.Count() >= 2);
        }

        // TS_TA2
        [Fact]
        public async Task GetAllAsync_ObrisaniTermini_NisuUListi()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);
            await CreateTestAvailability(profile, isDeleted: false);
            await CreateTestAvailability(profile, isDeleted: true);

            var service = new TrainerAvailabilityService(_context);
            var result = await service.GetAllAsync();

            var nasihAktivnih = result.Count(a => _insertedAvailabilityIds.Contains(a.Id) && a.IsAvailable);
            var nasihObrisanih = _insertedAvailabilityIds.Count - nasihAktivnih;

            Assert.Equal(1, nasihAktivnih);
        }

        // TS_TA3
        [Fact]
        public async Task GetByIdAsync_TerminPostoji_VracaTermin()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);
            var availability = await CreateTestAvailability(profile);

            var service = new TrainerAvailabilityService(_context);
            var result = await service.GetByIdAsync(availability.ID);

            Assert.NotNull(result);
            Assert.True(result.IsAvailable);
        }

        // TS_TA4
        [Fact]
        public async Task GetByIdAsync_TerminNePostoji_VracaNull()
        {
            var service = new TrainerAvailabilityService(_context);
            var result = await service.GetByIdAsync(-9999);
            Assert.Null(result);
        }

        // TS_TA5
        [Fact]
        public async Task GetByTrainerIdAsync_TrenerImaTermine_VracaTermine()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            var profile1 = await CreateTestProfile(user1);
            var profile2 = await CreateTestProfile(user2);

            await CreateTestAvailability(profile1);
            await CreateTestAvailability(profile1);
            await CreateTestAvailability(profile2);

            var service = new TrainerAvailabilityService(_context);
            var result = await service.GetByTrainerIdAsync(profile1.ID);

            Assert.Equal(2, result.Count());
        }

        // TS_TA6
        [Fact]
        public async Task CreateAsync_ValidniPodaci_KreiraTermin()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);

            var service = new TrainerAvailabilityService(_context);
            var dto = new CreateTrainerAvailabilityDto
            {
                TrainerProfileId = profile.ID,
                StartTime = DateTime.UtcNow.AddHours(3),
                EndTime = DateTime.UtcNow.AddHours(4)
            };

            var result = await service.CreateAsync(dto);
            if (result != null) _insertedAvailabilityIds.Add(result.Id);

            Assert.NotNull(result);
            Assert.True(result.IsAvailable);
        }

        // TS_TA7
        [Fact]
        public async Task CreateAsync_NepostojeciTrener_VracaNull()
        {
            var service = new TrainerAvailabilityService(_context);

            var dto = new CreateTrainerAvailabilityDto
            {
                TrainerProfileId = -9999,
                StartTime = DateTime.UtcNow.AddHours(1),
                EndTime = DateTime.UtcNow.AddHours(2)
            };

            var result = await service.CreateAsync(dto);
            Assert.Null(result);
        }

        // TS_TA8
        [Fact]
        public async Task DeleteAsync_TerminPostoji_VracaTrue()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);
            var availability = await CreateTestAvailability(profile);

            var service = new TrainerAvailabilityService(_context);
            var result = await service.DeleteAsync(availability.ID);

            Assert.True(result);
        }

        // TS_TA9
        [Fact]
        public async Task DeleteAsync_TerminNePostoji_VracaFalse()
        {
            var service = new TrainerAvailabilityService(_context);
            var result = await service.DeleteAsync(-9999);
            Assert.False(result);
        }

        // TS_TA10
        [Fact]
        public async Task DeleteAsync_NakonBrisanja_TerminJeOznacenKaoObrisan()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);
            var availability = await CreateTestAvailability(profile);

            var service = new TrainerAvailabilityService(_context);
            await service.DeleteAsync(availability.ID);

            var updated = await _context.TrainerAvailabilities
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(a => a.ID == availability.ID);

            Assert.True(updated!.is_deleted);
        }
    }
}
