// testovi koji dohvataju vece kolicine podataka koriste limit od 3 sekunde umesto 2 sekunde iz specifikacije
// razlog je sto se integration testovi povezuju na udaljenu Neon cloud bazu sto unosi dodatno kasnjenje zbog internet konekcije

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class OrderIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private OrderService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new OrderService(_context);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_O1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_O2 - dohvatanje svih porudzbina iz prave baze
        [Fact]
        public async Task GetAllAsync_PravaBaza_VracaListu()
        {
            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.True(result.Count() >= 0);
        }

        // TS_IT_O3 - dohvatanje nepostojece porudzbine vraca null
        [Fact]
        public async Task GetByIdAsync_NepostojecaPorudzbina_VracaNull()
        {
            var result = await _service.GetByIdAsync(999999);

            Assert.Null(result);
        }

        // TS_IT_O4 - dohvatanje porudzbina po nepostojecem user id-u vraca praznu listu
        [Fact]
        public async Task GetByUserIdAsync_NepostojeciKorisnik_VracaPraznaListu()
        {
            var result = await _service.GetByUserIdAsync(999999);

            Assert.Empty(result);
        }

        // TS_IT_O5 - azuriranje statusa nepostojece porudzbine vraca null
        [Fact]
        public async Task UpdateStatusAsync_NepostojecaPorudzbina_VracaNull()
        {
            var result = await _service.UpdateStatusAsync(999999, Order_Status.Confirmed);

            Assert.Null(result);
        }

        // TS_IT_O6 - dohvatanje prve porudzbine iz baze ako postoji
        [Fact]
        public async Task GetByIdAsync_PravaBaza_VracaPorudzbinu()
        {
            var prvaPorudzbina = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync();

            if (prvaPorudzbina == null) return;

            var result = await _service.GetByIdAsync(prvaPorudzbina.ID);

            Assert.NotNull(result);
            Assert.Equal(prvaPorudzbina.order_number, result.OrderNumber);
        }

        // TS_IT_O7 - vreme odziva dohvatanja svih porudzbina ispod 3 sekunde
        [Fact]
        public async Task GetAllAsync_VremeOdziva_ManjeOd3Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_O8 - vreme odziva dohvatanja porudzbine po id-u ispod 2 sekunde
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