// integration testovi za TrainingAppointmentService pokrivaju samo read operacije jer su write operacije (zakazivanje i otkazivanje termina) pokrivene u unit testovima
// testovi koji dohvataju vece kolicine podataka koriste limit od 3 sekunde umesto 2 sekunde iz specifikacije
// integration testovi se povezuju na udaljenu Neon cloud bazu sto unosi dodatno kasnjenje zbog internet konekcije

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class TrainingAppointmentIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private TrainingAppointmentService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new TrainingAppointmentService(_context);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_TAP1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_TAP2 - dohvatanje svih zakazanih termina iz prave baze
        [Fact]
        public async Task GetAllAsync_PravaBaza_VracaListu()
        {
            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.True(result.Count() >= 0);
        }

        // TS_IT_TAP3 - dohvatanje nepostojeceg termina vraca null
        [Fact]
        public async Task GetByIdAsync_NepostojeciTermin_VracaNull()
        {
            var result = await _service.GetByIdAsync(999999);

            Assert.Null(result);
        }

        // TS_IT_TAP4 - dohvatanje termina po nepostojecem user id-u vraca praznu listu
        [Fact]
        public async Task GetByUserIdAsync_NepostojeciKorisnik_VracaPraznaListu()
        {
            var result = await _service.GetByUserIdAsync(999999);

            Assert.Empty(result);
        }

        // TS_IT_TAP5 - dohvatanje termina po nepostojecem trener id-u vraca praznu listu
        [Fact]
        public async Task GetByTrainerIdAsync_NepostojeciTrener_VracaPraznaListu()
        {
            var result = await _service.GetByTrainerIdAsync(999999);

            Assert.Empty(result);
        }

        // TS_IT_TAP6 - otkazivanje nepostojeceg termina vraca false
        [Fact]
        public async Task CancelAsync_NepostojeciTermin_VracaFalse()
        {
            var result = await _service.CancelAsync(999999);

            Assert.False(result);
        }

        // TS_IT_TAP7 - dohvatanje prvog termina iz baze ako postoji
        [Fact]
        public async Task GetByIdAsync_PravaBaza_VracaTermin()
        {
            var prviTermin = await _context.TrainingAppointments
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync();

            if (prviTermin == null) return;

            var result = await _service.GetByIdAsync(prviTermin.ID);

            Assert.NotNull(result);
            Assert.Equal(prviTermin.ID, result.Id);
        }

        // TS_IT_TAP8 - vreme odziva dohvatanja svih termina ispod 3 sekunde
        [Fact]
        public async Task GetAllAsync_VremeOdziva_ManjeOd3Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_TAP9 - vreme odziva dohvatanja termina po id-u ispod 2 sekunde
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