// testovi koji dohvataju vece kolicine podataka koriste limit od 3 sekunde umesto 2 sekunde iz specifikacije
// razlog je sto se integration testovi povezuju na udaljenu Neon cloud bazu sto unosi dodatno kasnjenje zbog internet konekcije

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class GymAccessLogIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private GymAccessLogService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new GymAccessLogService(_context);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_GAL1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_GAL2 - dohvatanje svih logova iz prave baze
        [Fact]
        public async Task GetAllAsync_PravaBaza_VracaListu()
        {
            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.True(result.Count() >= 0);
        }

        // TS_IT_GAL3 - dohvatanje loga po nepostojecem id-u vraca null
        [Fact]
        public async Task GetByIdAsync_NepostojeciLog_VracaNull()
        {
            var result = await _service.GetByIdAsync(999999);

            Assert.Null(result);
        }

        // TS_IT_GAL4 - dohvatanje logova po nepostojecem user id-u vraca praznu listu
        [Fact]
        public async Task GetByUserIdAsync_NepostojeciKorisnik_VracaPraznaListu()
        {
            var result = await _service.GetByUserIdAsync(999999);

            Assert.Empty(result);
        }

        // TS_IT_GAL5 - broj korisnika trenutno u teretani
        [Fact]
        public async Task GetLiveCountAsync_PravaBaza_VracaBroj()
        {
            var result = await _service.GetLiveCountAsync();

            // broj mora biti nula ili vise
            Assert.True(result >= 0);
        }

        // TS_IT_GAL6 - dnevna statistika vraca 24 tacke
        [Fact]
        public async Task GetHourlyStatsAsync_PravaBaza_Vraca24Tacke()
        {
            var result = await _service.GetHourlyStatsAsync(DateTime.UtcNow);

            Assert.Equal(24, result.Length);
        }

        // TS_IT_GAL7 - dnevna statistika vraca tacan broj tacaka
        [Fact]
        public async Task GetDailyStatsAsync_PravaBaza_VracaTacke()
        {
            var result = await _service.GetDailyStatsAsync(DateTime.UtcNow.AddDays(-7), 7);

            // za 7 dana mora biti 7 tacaka
            Assert.Equal(7, result.Length);
        }

        // TS_IT_GAL8 - vreme odziva dohvatanja svih logova ispod 3 sekunde
        [Fact]
        public async Task GetAllAsync_VremeOdziva_ManjeOd3Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_GAL9 - vreme odziva live count ispod 2 sekunde
        [Fact]
        public async Task GetLiveCountAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetLiveCountAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"live count je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_GAL10 - vreme odziva satne statistike ispod 2 sekunde
        [Fact]
        public async Task GetHourlyStatsAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetHourlyStatsAsync(DateTime.UtcNow);
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"satna statistika je trajala {stoperica.ElapsedMilliseconds}ms");
        }
    }
}