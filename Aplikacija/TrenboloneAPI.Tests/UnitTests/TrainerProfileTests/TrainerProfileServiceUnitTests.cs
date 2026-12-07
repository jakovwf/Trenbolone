using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.TrainerProfileTests
{
    [Collection("Integration")]
    public class TrainerProfileServiceUnitTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedUserIds = new();
        private readonly List<int> _insertedProfileIds = new();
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

        private async Task<TrainerProfiles> CreateTestProfile(User user, bool isOnline = true, bool isDeleted = false)
        {
            var profile = new TrainerProfiles
            {
                user_id = user.ID,
                user = user,
                bio = "Iskusan trener sa 5 godina iskustva",
                is_online = isOnline,
                is_deleted = isDeleted,
                Specializations = new List<string> { "Kardio", "Snaga" },
                Certifications = new List<string> { "ACE", "NASM" }
            };
            _context.TrainerProfiles.Add(profile);
            await _context.SaveChangesAsync();
            _insertedProfileIds.Add(profile.ID);
            return profile;
        }

        // TS_TP1
        [Fact]
        public async Task GetAllAsync_ImaProfilaTrenera_VracaListu()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            await CreateTestProfile(user1);
            await CreateTestProfile(user2);

            var service = new TrainerProfileService(_context, null!);
            var result = await service.GetAllAsync();

            Assert.True(result.Count() >= 2);
        }

        // TS_TP2
        [Fact]
        public async Task GetByIdAsync_ProfilPostoji_VracaProfil()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);

            var service = new TrainerProfileService(_context, null!);
            var result = await service.GetByIdAsync(profile.ID);

            Assert.NotNull(result);
            Assert.Equal("Marko Trener", result.TrainerFullName);
        }

        // TS_TP3
        [Fact]
        public async Task GetByIdAsync_ProfilNePostoji_VracaNull()
        {
            var service = new TrainerProfileService(_context, null!);
            var result = await service.GetByIdAsync(-9999);
            Assert.Null(result);
        }

        // TS_TP4
        [Fact]
        public async Task IsTrainerActiveAsync_TrenerJeAktivan_VracaTrue()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user, isOnline: true);

            var service = new TrainerProfileService(_context, null!);
            var result = await service.IsTrainerActiveAsync(profile.ID);

            Assert.True(result);
        }

        // TS_TP5
        [Fact]
        public async Task IsTrainerActiveAsync_TrenerNijeAktivan_VracaFalse()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user, isOnline: false);

            var service = new TrainerProfileService(_context, null!);
            var result = await service.IsTrainerActiveAsync(profile.ID);

            Assert.False(result);
        }

        // TS_TP6
        [Fact]
        public async Task IsTrainerActiveAsync_TrenerNePostoji_VracaFalse()
        {
            var service = new TrainerProfileService(_context, null!);
            var result = await service.IsTrainerActiveAsync(-9999);
            Assert.False(result);
        }

        // TS_TP7
        [Fact]
        public async Task CreateAsync_ValidniPodaciBezSlike_KreiraProfil()
        {
            var user = await CreateTestUser();

            var service = new TrainerProfileService(_context, null!);
            var dto = new CreateTrainerProfileDto
            {
                UserId = user.ID,
                Bio = "Bio novog trenera",
                Specializations = new List<string> { "Yoga" },
                Certifications = new List<string> { "RYT-200" }
            };

            var result = await service.CreateAsync(dto, null);
            if (result != null) _insertedProfileIds.Add(result.Id);

            Assert.NotNull(result);
            Assert.Equal("Bio novog trenera", result.Bio);
        }

        // TS_TP8
        [Fact]
        public async Task CreateAsync_SaSpecijalizacijama_CuvaSpecijalizacije()
        {
            var user = await CreateTestUser();

            var service = new TrainerProfileService(_context, null!);
            var dto = new CreateTrainerProfileDto
            {
                UserId = user.ID,
                Bio = "Bio trenera",
                Specializations = new List<string> { "Kardio", "Snaga", "Pilates" },
                Certifications = new List<string> { "ACE" }
            };

            var result = await service.CreateAsync(dto, null);
            if (result != null) _insertedProfileIds.Add(result.Id);

            Assert.Equal(3, result!.Specializations.Count);
        }

        // TS_TP9
        [Fact]
        public async Task GetByIdAsync_ProfilSaKorisnikom_VracaTacnoIme()
        {
            var user = await CreateTestUser();
            var profile = await CreateTestProfile(user);

            var service = new TrainerProfileService(_context, null!);
            var result = await service.GetByIdAsync(profile.ID);

            Assert.Equal("Marko Trener", result!.TrainerFullName);
        }

        // TS_TP10
        [Fact]
        public async Task GetAllAsync_ObrisaniProfil_NijeUListi()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            await CreateTestProfile(user1, isDeleted: false);
            await CreateTestProfile(user2, isDeleted: true);

            var service = new TrainerProfileService(_context, null!);
            var result = await service.GetAllAsync();

            var nasihAktivnih = result.Count(p =>
                p.TrainerFullName == "Marko Trener" &&
                _insertedProfileIds.Contains(p.Id));

            Assert.Equal(1, nasihAktivnih);
        }
    }
}