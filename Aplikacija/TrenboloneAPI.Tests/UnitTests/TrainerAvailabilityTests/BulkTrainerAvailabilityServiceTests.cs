using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.TrainerAvailabilityTests
{
    public class BulkTrainerAvailabilityServiceTests
    {
        [Fact]
        public async Task CreateBulkAsync_MesovitiSlotovi_KreiraValidneIPreskacePreklapanja()
        {
            await using var context = CreateContext();
            var profile = await CreateProfile(context);
            var existingStart = DateTime.UtcNow.AddHours(2);
            context.TrainerAvailabilities.Add(CreateAvailability(profile.ID, existingStart));
            await context.SaveChangesAsync();
            var validStart = DateTime.UtcNow.AddHours(4);
            var service = new TrainerAvailabilityService(context);
            var dto = new BulkCreateTrainerAvailabilityDto
            {
                TrainerProfileId = profile.ID,
                Slots =
                [
                    new() { StartTime = existingStart, EndTime = existingStart.AddHours(1) },
                    new() { StartTime = validStart, EndTime = validStart.AddHours(1) },
                    new() { StartTime = validStart, EndTime = validStart.AddHours(1) }
                ]
            };

            var result = await service.CreateBulkAsync(dto);
            var created = await context.TrainerAvailabilities
                .Where(a => a.trainerProfileID == profile.ID)
                .ToListAsync();

            Assert.NotNull(result);
            Assert.Equal(1, result.CreatedCount);
            Assert.Equal(2, result.SkippedCount);
            Assert.Equal(2, created.Count);
        }

        [Fact]
        public async Task CreateBulkAsync_PonovljenBatch_NePraviDuplikate()
        {
            await using var context = CreateContext();
            var profile = await CreateProfile(context);
            var start = DateTime.UtcNow.AddHours(5);
            var service = new TrainerAvailabilityService(context);
            var dto = new BulkCreateTrainerAvailabilityDto
            {
                TrainerProfileId = profile.ID,
                Slots = [new() { StartTime = start, EndTime = start.AddHours(1) }]
            };

            var first = await service.CreateBulkAsync(dto);
            var second = await service.CreateBulkAsync(dto);
            var created = await context.TrainerAvailabilities
                .Where(a => a.trainerProfileID == profile.ID)
                .ToListAsync();

            Assert.NotNull(first);
            Assert.NotNull(second);
            Assert.Equal(1, first.CreatedCount);
            Assert.Equal(0, second.CreatedCount);
            Assert.Equal(1, second.SkippedCount);
            Assert.Single(created);
        }

        private static ProjContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new ProjContext(options);
        }

        private static async Task<TrainerProfiles> CreateProfile(ProjContext context)
        {
            var user = new User
            {
                username = "bulk-trainer",
                normalized_username = "BULK-TRAINER",
                email = "bulk-trainer@test.com",
                normalized_email = "BULK-TRAINER@TEST.COM",
                password = "hash",
                first_name = "Bulk",
                last_name = "Trainer",
                phonenumber = "0601234567",
                type = user_type.Trener
            };
            var profile = new TrainerProfiles
            {
                user = user,
                bio = "Bulk trainer",
                is_online = true,
                is_deleted = false
            };
            context.TrainerProfiles.Add(profile);
            await context.SaveChangesAsync();
            return profile;
        }

        private static TrainerAvailabilities CreateAvailability(int profileId, DateTime start) => new()
        {
            trainerProfileID = profileId,
            start_time = start,
            end_time = start.AddHours(1),
            is_available = true,
            is_deleted = false
        };
    }
}
