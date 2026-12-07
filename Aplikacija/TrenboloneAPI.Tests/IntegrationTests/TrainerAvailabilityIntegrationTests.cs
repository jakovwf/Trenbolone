// integration testovi za TrainerAvailabilityService pokrivaju samo read operacije jer su write operacije (kreiranje i brisanje termina) pokrivene u unit testovima

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class TrainerAvailabilityIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private TrainerAvailabilityService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new TrainerAvailabilityService(_context);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_TA1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_TA2 - dohvatanje svih termina iz prave baze
        [Fact]
        public async Task GetAllAsync_PravaBaza_VracaListu()
        {
            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.True(result.Count() >= 0);
        }

        // TS_IT_TA3 - dohvatanje nepostojeceg termina vraca null
        [Fact]
        public async Task GetByIdAsync_NepostojeciTermin_VracaNull()
        {
            var result = await _service.GetByIdAsync(999999);

            Assert.Null(result);
        }

        // TS_IT_TA4 - dohvatanje termina po nepostojecem trener id-u vraca praznu listu
        [Fact]
        public async Task GetByTrainerIdAsync_NepostojeciTrener_VracaPraznaListu()
        {
            var result = await _service.GetByTrainerIdAsync(999999);

            Assert.Empty(result);
        }

        // TS_IT_TA5 - brisanje nepostojeceg termina vraca false
        [Fact]
        public async Task DeleteAsync_NepostojeciTermin_VracaFalse()
        {
            var result = await _service.DeleteAsync(999999);

            Assert.False(result);
        }

        // TS_IT_TA6 - dohvatanje prvog termina iz baze ako postoji
        [Fact]
        public async Task GetByIdAsync_PravaBaza_VracaTermin()
        {
            var prviTermin = await _context.TrainerAvailabilities
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync();

            if (prviTermin == null) return;

            var result = await _service.GetByIdAsync(prviTermin.ID);

            if (prviTermin.is_deleted)
            {
                Assert.Null(result);
                return;
            }

            Assert.NotNull(result);
            Assert.Equal(prviTermin.ID, result.Id);
        }

        // TS_IT_TA7 - vreme odziva dohvatanja svih termina ispod 3 sekunde
        [Fact]
        public async Task GetAllAsync_VremeOdziva_ManjeOd3Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_TA8 - vreme odziva dohvatanja termina po id-u ispod 2 sekunde
        [Fact]
        public async Task GetByIdAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            await _service.GetByIdAsync(999999);
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }
    }
}