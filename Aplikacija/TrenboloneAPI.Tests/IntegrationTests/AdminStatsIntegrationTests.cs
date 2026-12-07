
// integration testovi za AdminStatsService koji pisu u bazu
// su izostavljeni jer sve metode ovog servisa su read-only operacije


// testovi koji dohvataju vece kolicine podataka
// koriste limit od 3 sekunde umesto 2 sekunde iz specifikacije
// integration testovi se povezuju na udaljenu Neon cloud bazu
// sto unosi dodatno kasnjenje zbog internet konekcije


using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class AdminStatsIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private AdminStatsService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new AdminStatsService(_context);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_AS1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_AS2 - trenutni broj korisnika u teretani
        [Fact]
        public async Task GetCurrentUsersAsync_PravaBaza_VracaBroj()
        {
            var result = await _service.GetCurrentUsersAsync();

            Assert.True(result >= 0);
        }

        // TS_IT_AS3 - statistika poseta za dan vraca 24 tacke
        [Fact]
        public async Task GetVisitStatsAsync_ZaDan_Vraca24Tacke()
        {
            var result = await _service.GetVisitStatsAsync("day");

            Assert.Equal(24, result.Count);
        }

        // TS_IT_AS4 - statistika poseta za nedelju vraca 7 tacaka
        [Fact]
        public async Task GetVisitStatsAsync_ZaNedelju_Vraca7Tacaka()
        {
            var result = await _service.GetVisitStatsAsync("week");

            Assert.Equal(7, result.Count);
        }

        // TS_IT_AS5 - statistika poseta za mesec vraca tacke
        [Fact]
        public async Task GetVisitStatsAsync_ZaMesec_VracaTacke()
        {
            var result = await _service.GetVisitStatsAsync("month");

            Assert.True(result.Count > 0);
        }

        // TS_IT_AS6 - statistika prihoda za dan vraca 24 tacke
        [Fact]
        public async Task GetRevenueStatsAsync_ZaDan_Vraca24Tacke()
        {
            var result = await _service.GetRevenueStatsAsync("day");

            Assert.Equal(24, result.Count);
        }

        // TS_IT_AS7 - statistika prihoda za nedelju vraca 7 tacaka
        [Fact]
        public async Task GetRevenueStatsAsync_ZaNedelju_Vraca7Tacaka()
        {
            var result = await _service.GetRevenueStatsAsync("week");

            Assert.Equal(7, result.Count);
        }

        // TS_IT_AS8 - business overview vraca rezultat
        [Fact]
        public async Task GetBusinessOverviewAsync_PravaBaza_VracaRezultat()
        {
            var result = await _service.GetBusinessOverviewAsync("week", 5);

            Assert.NotNull(result);
            Assert.NotNull(result.TopProducts);
            Assert.NotNull(result.TopMemberships);
        }

        // TS_IT_AS9 - vreme odziva trenutnog broja korisnika ispod 2 sekunde
        [Fact]
        public async Task GetCurrentUsersAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            await _service.GetCurrentUsersAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_AS10 - vreme odziva statistike poseta ispod 3 sekunde
        [Fact]
        public async Task GetVisitStatsAsync_VremeOdziva_ManjeOd3Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            await _service.GetVisitStatsAsync("week");
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_AS11 - vreme odziva statistike prihoda ispod 3 sekunde
        [Fact]
        public async Task GetRevenueStatsAsync_VremeOdziva_ManjeOd3Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            await _service.GetRevenueStatsAsync("week");
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_AS12 - vreme odziva business overview ispod 3 sekunde
        [Fact]
        public async Task GetBusinessOverviewAsync_VremeOdziva_ManjeOd3Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            await _service.GetBusinessOverviewAsync("week", 5);
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }
    }
}