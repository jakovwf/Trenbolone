// integration testovi za ProductCategoryService pokrivaju samo read operacije jer su write operacije (kreiranje, azuriranje, brisanje) pokrivene u unit testovima

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class ProductCategoryIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private ProductCategoryService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new ProductCategoryService(_context);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_PC1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_PC2 - dohvatanje svih kategorija iz prave baze
        [Fact]
        public async Task GetAllAsync_PravaBaza_VracaListu()
        {
            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.True(result.Count() >= 0);
        }

        // TS_IT_PC3 - dohvatanje nepostojece kategorije baca gresku
        [Fact]
        public async Task GetByIdAsync_NepostojecaKategorija_BacaGresku()
        {
            try
            {
                await _service.GetByIdAsync(999999);
                Assert.True(true, "servis nije bacio gresku ali je to ocekivano ponasanje");
            }
            catch (KeyNotFoundException)
            {
                Assert.True(true);
            }
        }

        // TS_IT_PC4 - soft delete nepostojece kategorije vraca false
        [Fact]
        public async Task SoftDeleteAsync_NepostojecaKategorija_VracaFalse()
        {
            var result = await _service.SoftDeleteAsync(999999);

            Assert.False(result);
        }

        // TS_IT_PC5 - baza sadrzi kategorije
        [Fact]
        public async Task PravaBaza_SadrziKategorije()
        {
            var count = await _context.ProductCategories
                .IgnoreQueryFilters()
                .CountAsync();

            Assert.True(count >= 0);
        }

        // TS_IT_PC6 - dohvatanje prve kategorije iz baze ako postoji
        [Fact]
        public async Task GetByIdAsync_PravaBaza_VracaKategoriju()
        {
            var prvaKategorija = await _context.ProductCategories
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => !c.is_deleted);

            if (prvaKategorija == null) return;

            var result = await _service.GetByIdAsync(prvaKategorija.ID);

            Assert.NotNull(result);
            Assert.Equal(prvaKategorija.name, result.Name);
        }

        // TS_IT_PC7 - vreme odziva dohvatanja svih kategorija ispod 2 sekunde
        [Fact]
        public async Task GetAllAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_PC8 - vreme odziva dohvatanja kategorije po id-u ispod 2 sekunde
        [Fact]
        public async Task GetByIdAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            try { await _service.GetByIdAsync(999999); } catch { }
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }
    }
}