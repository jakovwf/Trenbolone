using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.TrainingAppointmentTests
{
    [Collection("Integration")]
    public class TrainingAppointmentAdvancedTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedUserIds = new();
        private readonly List<int> _insertedProfileIds = new();
        private readonly List<int> _insertedAvailabilityIds = new();
        private readonly List<int> _insertedAppointmentIds = new();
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
            if (_insertedAppointmentIds.Any())
            {
                var appointments = await _context.TrainingAppointments
                    .Where(a => _insertedAppointmentIds.Contains(a.ID))
                    .ToListAsync();
                _context.TrainingAppointments.RemoveRange(appointments);
                await _context.SaveChangesAsync();
            }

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

        private async Task<User> CreateTestUser(user_type type = user_type.Korisnik)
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
                type = type,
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
            TrainerProfiles profile, bool isAvailable = true)
        {
            var availability = new TrainerAvailabilities
            {
                trainerProfileID = profile.ID,
                trainerProfile = profile,
                start_time = DateTime.UtcNow.AddHours(1),
                end_time = DateTime.UtcNow.AddHours(2),
                is_available = isAvailable,
                is_deleted = false
            };
            _context.TrainerAvailabilities.Add(availability);
            await _context.SaveChangesAsync();
            _insertedAvailabilityIds.Add(availability.ID);
            return availability;
        }

        private async Task<TrainingAppointments> CreateTestAppointment(
            TrainerAvailabilities availability, User korisnik,
            AppointmentStatus status = AppointmentStatus.Zakazano)
        {
            var appointment = new TrainingAppointments
            {
                trainerAvailabilityID = availability.ID,
                trainerAvailability = availability,
                userID = korisnik.ID,
                user = korisnik,
                status = status,
                created_at = DateTime.UtcNow
            };
            _context.TrainingAppointments.Add(appointment);
            await _context.SaveChangesAsync();
            _insertedAppointmentIds.Add(appointment.ID);
            return appointment;
        }

        private async Task CreateActiveMembership(int userId)
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var membership = new Membership
            {
                Name = $"Clanarina{uniqueTag}",
                DurationDays = 30,
                Price = 2000,
                Description = "opis",
                IsActive = true,
                IsDeleted = false
            };
            _context.Memberships.Add(membership);
            await _context.SaveChangesAsync();
            _insertedMembershipIds.Add(membership.Id);

            var userMembership = new UserMemberships
            {
                user_id = userId,
                membership_id = membership.Id,
                start_date = DateTime.UtcNow.AddDays(-5),
                end_date = DateTime.UtcNow.AddDays(25),
                payment_status = "paid",
                payment_method = "card"
            };
            _context.UserMemberships.Add(userMembership);
            await _context.SaveChangesAsync();
            _insertedUserMembershipIds.Add(userMembership.ID);
        }

        // scenario: kompletan ciklus zakazivanja i otkazivanja termina
        [Fact]
        public async Task KompleksanCiklus_ZakazivanjIOtkazivanje()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik = await CreateTestUser(user_type.Korisnik);
            await CreateActiveMembership(korisnik.ID);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, true);

            _context.ChangeTracker.Clear();

            var service = new TrainingAppointmentService(_context);

            var zakazan = await service.BookAsync(new CreateTrainingAppointmentDto
            {
                TrainerAvailabilityId = availability.ID,
                UserId = korisnik.ID
            });
            if (zakazan != null) _insertedAppointmentIds.Add(zakazan.Id);

            Assert.NotNull(zakazan);
            Assert.Equal("Zakazano", zakazan.Status);

            var updatedAvailability = await _context.TrainerAvailabilities.FindAsync(availability.ID);
            Assert.False(updatedAvailability!.is_available);

            var otkazan = await service.CancelAsync(zakazan.Id);
            Assert.True(otkazan);

            var slobodan = await _context.TrainerAvailabilities.FindAsync(availability.ID);
            Assert.True(slobodan!.is_available);

            var dohvacen = await service.GetByIdAsync(zakazan.Id);
            Assert.Equal("Otkazano", dohvacen!.Status);
        }

        // scenario: pokusaj zakazivanja zauzetog termina vraca null
        [Fact]
        public async Task ZakazivanjZauzetogTermina_VracaNull()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik1 = await CreateTestUser(user_type.Korisnik);
            var korisnik2 = await CreateTestUser(user_type.Korisnik);
            await CreateActiveMembership(korisnik1.ID);
            await CreateActiveMembership(korisnik2.ID);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, true);

            _context.ChangeTracker.Clear();

            var service = new TrainingAppointmentService(_context);

            var zakazan = await service.BookAsync(new CreateTrainingAppointmentDto
            {
                TrainerAvailabilityId = availability.ID,
                UserId = korisnik1.ID
            });
            if (zakazan != null) _insertedAppointmentIds.Add(zakazan.Id);
            Assert.NotNull(zakazan);

            var pokusaj = await service.BookAsync(new CreateTrainingAppointmentDto
            {
                TrainerAvailabilityId = availability.ID,
                UserId = korisnik2.ID
            });
            Assert.Null(pokusaj);
        }

        // scenario: dohvati termine po korisniku i po treneru
        [Fact]
        public async Task DohvatiTermine_PoKorisniku_IPoTreneru()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik = await CreateTestUser(user_type.Korisnik);
            var profile = await CreateTestProfile(trenerUser);
            var availability1 = await CreateTestAvailability(profile, false);
            var availability2 = await CreateTestAvailability(profile, false);

            await CreateTestAppointment(availability1, korisnik);
            await CreateTestAppointment(availability2, korisnik);

            var service = new TrainingAppointmentService(_context);

            var poKorisniku = await service.GetByUserIdAsync(korisnik.ID);
            Assert.Equal(2, poKorisniku.Count());

            var poTreneru = await service.GetByTrainerIdAsync(profile.ID);
            Assert.Equal(2, poTreneru.Count());
        }

        // scenario: otkazivanje vec otkazanog termina vraca false
        [Fact]
        public async Task OtkazivanjeVecOtkazanogTermina_VracaFalse()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik = await CreateTestUser(user_type.Korisnik);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, false);
            var appointment = await CreateTestAppointment(availability, korisnik, AppointmentStatus.Otkazano);

            var service = new TrainingAppointmentService(_context);
            var rezultat = await service.CancelAsync(appointment.ID);
            Assert.False(rezultat);
        }

        // scenario: zakazivanje sa nepostojecim korisnikom ili terminom vraca null
        [Fact]
        public async Task Zakazivanje_NepostojeciKorisnikIliTermin_VracaNull()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, true);

            var service = new TrainingAppointmentService(_context);

            var rezultat1 = await service.BookAsync(new CreateTrainingAppointmentDto
            {
                TrainerAvailabilityId = availability.ID,
                UserId = -9999
            });
            Assert.Null(rezultat1);

            var rezultat2 = await service.BookAsync(new CreateTrainingAppointmentDto
            {
                TrainerAvailabilityId = -9999,
                UserId = trenerUser.ID
            });
            Assert.Null(rezultat2);
        }
    }
}