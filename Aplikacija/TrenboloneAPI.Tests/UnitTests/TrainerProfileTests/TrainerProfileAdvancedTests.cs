using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.TrainerProfileTests
{
    [Collection("Integration")]
    public class TrainerProfileAdvancedTests : IAsyncLifetime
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

        private async Task<User> CreateTestUser(string ime = "Marko")
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var user = new User
            {
                username = $"trener{uniqueTag}",
                normalized_username = $"trener{uniqueTag}".ToUpper(),
                email = $"trener{uniqueTag}@test.com",
                normalized_email = $"trener{uniqueTag}@test.com".ToUpper(),
                password = BCrypt.Net.BCrypt.HashPassword("Test123!"),
                first_name = ime,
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

        private async Task<TrainerProfileResponseDto> CreateAndTrack(
            TrainerProfileService service, CreateTrainerProfileDto dto)
        {
            var result = await service.CreateAsync(dto, null);
            if (result != null) _insertedProfileIds.Add(result.Id);
            return result!;
        }

        // scenario: kreiraj profil, dohvati ga, proveri podatke
        [Fact]
        public async Task KreirajProfil_DohvatiGa_ProveriPodatke()
        {
            var user = await CreateTestUser("Marko");
            var service = new TrainerProfileService(_context, null!);

            var dto = new CreateTrainerProfileDto
            {
                UserId = user.ID,
                Bio = "Iskusan trener sa 5 godina iskustva",
                Specializations = new List<string> { "Kardio", "Snaga" },
                Certifications = new List<string> { "ACE", "NASM" }
            };

            var kreiran = await CreateAndTrack(service, dto);

            Assert.NotNull(kreiran);
            Assert.Equal("Iskusan trener sa 5 godina iskustva", kreiran.Bio);
            Assert.Equal(2, kreiran.Specializations.Count);
            Assert.Equal(2, kreiran.Certifications.Count);
            Assert.Equal("Marko Trener", kreiran.TrainerFullName);
        }

        // scenario: kreiraj vise profila, dohvati sve, proveri broj
        [Fact]
        public async Task KreirajViseProfila_DohvatiSve_ProveriTacanBroj()
        {
            var user1 = await CreateTestUser("Marko");
            var user2 = await CreateTestUser("Nikola");
            var user3 = await CreateTestUser("Stefan");

            var service = new TrainerProfileService(_context, null!);

            await CreateAndTrack(service, new CreateTrainerProfileDto
            {
                UserId = user1.ID,
                Bio = "Bio trenera 1",
                Specializations = new List<string> { "Kardio" },
                Certifications = new List<string> { "ACE" }
            });

            await CreateAndTrack(service, new CreateTrainerProfileDto
            {
                UserId = user2.ID,
                Bio = "Bio trenera 2",
                Specializations = new List<string> { "Snaga" },
                Certifications = new List<string> { "NASM" }
            });

            await CreateAndTrack(service, new CreateTrainerProfileDto
            {
                UserId = user3.ID,
                Bio = "Bio trenera 3",
                Specializations = new List<string> { "Yoga" },
                Certifications = new List<string> { "RYT" }
            });

            var svi = await service.GetAllAsync();
            var nasih = svi.Count(p => _insertedProfileIds.Contains(p.Id));
            Assert.Equal(3, nasih);
        }

        // scenario: proveri da li je trener aktivan, pa ga deaktiviraj, pa ponovo provjeri
        [Fact]
        public async Task ProveriAktivnost_DeaktivirajTrenera_ProveriPonovo()
        {
            var user = await CreateTestUser();

            var profil = new TrainerProfiles
            {
                user_id = user.ID,
                user = user,
                bio = "Bio trenera",
                is_online = true,
                is_deleted = false,
                Specializations = new List<string> { "Kardio" },
                Certifications = new List<string> { "ACE" }
            };
            _context.TrainerProfiles.Add(profil);
            await _context.SaveChangesAsync();
            _insertedProfileIds.Add(profil.ID);

            var service = new TrainerProfileService(_context, null!);

            var aktivan = await service.IsTrainerActiveAsync(profil.ID);
            Assert.True(aktivan);

            profil.is_online = false;
            await _context.SaveChangesAsync();

            var neaktivan = await service.IsTrainerActiveAsync(profil.ID);
            Assert.False(neaktivan);
        }

        // scenario: kreiraj profil sa vise specijalizacija, proveri sve
        [Fact]
        public async Task KreirajProfilSaViseSpecijalizacija_ProveriSve()
        {
            var user = await CreateTestUser();
            var service = new TrainerProfileService(_context, null!);

            var dto = new CreateTrainerProfileDto
            {
                UserId = user.ID,
                Bio = "Bio trenera",
                Specializations = new List<string> { "Kardio", "Snaga", "Pilates", "Yoga" },
                Certifications = new List<string> { "ACE", "NASM", "RYT-200" }
            };

            var kreiran = await CreateAndTrack(service, dto);

            Assert.Equal(4, kreiran!.Specializations.Count);
            Assert.Equal(3, kreiran.Certifications.Count);
            Assert.Contains("Yoga", kreiran.Specializations);
            Assert.Contains("RYT-200", kreiran.Certifications);
        }

        // scenario: nepostojeci trener nije aktivan i GetById vraca null
        [Fact]
        public async Task NepostojeciTrener_NijeAktivanIGetByIdVracaNull()
        {
            var service = new TrainerProfileService(_context, null!);

            var aktivan = await service.IsTrainerActiveAsync(-9999);
            var dohvacen = await service.GetByIdAsync(-9999);

            Assert.False(aktivan);
            Assert.Null(dohvacen);
        }
    }
}