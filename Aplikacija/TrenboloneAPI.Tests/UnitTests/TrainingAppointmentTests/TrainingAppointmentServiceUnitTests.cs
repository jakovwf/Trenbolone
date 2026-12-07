using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.TrainingAppointmentTests
{
    [Collection("Integration")]
    public class TrainingAppointmentServiceUnitTests : IAsyncLifetime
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

        // TS_TAP1
        [Fact]
        public async Task GetAllAsync_ImaTermina_VracaListu()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik = await CreateTestUser(user_type.Korisnik);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, false);
            await CreateTestAppointment(availability, korisnik);

            var service = new TrainingAppointmentService(_context);
            var result = await service.GetAllAsync();

            Assert.True(result.Count() >= 1);
        }

        // TS_TAP2
        [Fact]
        public async Task GetByIdAsync_TerminPostoji_VracaTermin()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik = await CreateTestUser(user_type.Korisnik);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, false);
            var appointment = await CreateTestAppointment(availability, korisnik);

            var service = new TrainingAppointmentService(_context);
            var result = await service.GetByIdAsync(appointment.ID);

            Assert.NotNull(result);
            Assert.Equal("Zakazano", result.Status);
        }

        // TS_TAP3
        [Fact]
        public async Task GetByIdAsync_TerminNePostoji_VracaNull()
        {
            var service = new TrainingAppointmentService(_context);
            var result = await service.GetByIdAsync(-9999);
            Assert.Null(result);
        }

        // TS_TAP4
        [Fact]
        public async Task BookAsync_SlobodanTermin_KreiraZakazivanje()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik = await CreateTestUser(user_type.Korisnik);
            await CreateActiveMembership(korisnik.ID);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, true);

            var service = new TrainingAppointmentService(_context);
            var dto = new CreateTrainingAppointmentDto
            {
                TrainerAvailabilityId = availability.ID,
                UserId = korisnik.ID
            };

            var result = await service.BookAsync(dto);
            if (result != null) _insertedAppointmentIds.Add(result.Id);

            Assert.NotNull(result);
            Assert.Equal("Zakazano", result.Status);
        }

        // TS_TAP5
        [Fact]
        public async Task BookAsync_ZauzetTermin_VracaNull()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik = await CreateTestUser(user_type.Korisnik);
            await CreateActiveMembership(korisnik.ID);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, false);

            var service = new TrainingAppointmentService(_context);
            var dto = new CreateTrainingAppointmentDto
            {
                TrainerAvailabilityId = availability.ID,
                UserId = korisnik.ID
            };

            var result = await service.BookAsync(dto);
            Assert.Null(result);
        }

        // TS_TAP6
        [Fact]
        public async Task BookAsync_NepostojeciKorisnik_VracaNull()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, true);

            var service = new TrainingAppointmentService(_context);
            var dto = new CreateTrainingAppointmentDto
            {
                TrainerAvailabilityId = availability.ID,
                UserId = -9999
            };

            var result = await service.BookAsync(dto);
            Assert.Null(result);
        }

        // TS_TAP7
        [Fact]
        public async Task CancelAsync_ZakazanTermin_VracaTrue()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik = await CreateTestUser(user_type.Korisnik);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, false);
            var appointment = await CreateTestAppointment(availability, korisnik, AppointmentStatus.Zakazano);

            var service = new TrainingAppointmentService(_context);
            var result = await service.CancelAsync(appointment.ID);

            Assert.True(result);
        }

        // TS_TAP8
        [Fact]
        public async Task CancelAsync_VecOtkazanTermin_VracaFalse()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik = await CreateTestUser(user_type.Korisnik);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, false);
            var appointment = await CreateTestAppointment(availability, korisnik, AppointmentStatus.Otkazano);

            var service = new TrainingAppointmentService(_context);
            var result = await service.CancelAsync(appointment.ID);

            Assert.False(result);
        }

        // TS_TAP9
        [Fact]
        public async Task CancelAsync_NepostojeciTermin_VracaFalse()
        {
            var service = new TrainingAppointmentService(_context);
            var result = await service.CancelAsync(-9999);
            Assert.False(result);
        }

        // TS_TAP10
        [Fact]
        public async Task CancelAsync_NakonOtkazivanja_TerminTreneraJeSlobodan()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik = await CreateTestUser(user_type.Korisnik);
            var profile = await CreateTestProfile(trenerUser);
            var availability = await CreateTestAvailability(profile, false);
            var appointment = await CreateTestAppointment(availability, korisnik, AppointmentStatus.Zakazano);

            var service = new TrainingAppointmentService(_context);
            await service.CancelAsync(appointment.ID);

            var updatedAvailability = await _context.TrainerAvailabilities
                .FindAsync(availability.ID);
            Assert.True(updatedAvailability!.is_available);
        }

        // TS_TAP11
        [Fact]
        public async Task GetByUserIdAsync_KorisnikImaTermine_VracaTermine()
        {
            var trenerUser = await CreateTestUser(user_type.Trener);
            var korisnik1 = await CreateTestUser(user_type.Korisnik);
            var korisnik2 = await CreateTestUser(user_type.Korisnik);
            var profile = await CreateTestProfile(trenerUser);
            var availability1 = await CreateTestAvailability(profile, false);
            var availability2 = await CreateTestAvailability(profile, false);

            await CreateTestAppointment(availability1, korisnik1);
            await CreateTestAppointment(availability2, korisnik2);

            var service = new TrainingAppointmentService(_context);
            var result = await service.GetByUserIdAsync(korisnik1.ID);

            Assert.Single(result);
        }
    }
}