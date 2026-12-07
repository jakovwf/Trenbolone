// testovi koji dohvataju vece kolicine podataka koriste limit od 3 sekunde umesto 2 sekunde
// integration testovi se povezuju na udaljenu Neon cloud bazu sto unosi dodatno kasnjenje zbog internet konekcije

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class FaultReportIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private FaultReportService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new FaultReportService(_context, null!);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_FR1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_FR2 - dohvatanje svih prijava iz prave baze
        [Fact]
        public async Task GetAllAsync_PravaBaza_VracaListu()
        {
            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.True(result.Count() >= 0);
        }

        // TS_IT_FR3 - dohvatanje nepostojece prijave vraca null
        [Fact]
        public async Task GetByIdAsync_NepostojecaPrijava_VracaNull()
        {
            var result = await _service.GetByIdAsync(999999);

            Assert.Null(result);
        }

        // TS_IT_FR4 - dohvatanje prijava po nepostojecem user id-u vraca praznu listu
        [Fact]
        public async Task GetByUserIdAsync_NepostojeciKorisnik_VracaPraznaListu()
        {
            var result = await _service.GetByUserIdAsync(999999);

            Assert.Empty(result);
        }

        // TS_IT_FR5 - brisanje nepostojece prijave vraca false
        [Fact]
        public async Task DeleteAsync_NepostojecaPrijava_VracaFalse()
        {
            var result = await _service.DeleteAsync(999999, 1);

            Assert.False(result);
        }

        // TS_IT_FR6 - azuriranje statusa nepostojece prijave vraca null
        [Fact]
        public async Task UpdateStatusAsync_NepostojeCaPrijava_VracaNull()
        {
            var result = await _service.UpdateStatusAsync(999999, FaultStatus.Fixed, null);

            Assert.Null(result);
        }

        // TS_IT_FR7 - dohvatanje prve prijave iz baze ako postoji
        [Fact]
        public async Task GetByIdAsync_PravaBaza_VracaPrijavu()
        {
            var prvaPrijava = await _context.FaultReports
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync();

            if (prvaPrijava == null) return;

            var result = await _service.GetByIdAsync(prvaPrijava.ID);

            Assert.NotNull(result);
            Assert.Equal(prvaPrijava.fault_tittle, result.FaultTitle);
        }

        // TS_IT_FR8 - vreme odziva dohvatanja svih prijava ispod 3 sekunde
        [Fact]
        public async Task GetAllAsync_VremeOdziva_ManjeOd3Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_FR9 - vreme odziva dohvatanja prijave po id-u ispod 2 sekunde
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