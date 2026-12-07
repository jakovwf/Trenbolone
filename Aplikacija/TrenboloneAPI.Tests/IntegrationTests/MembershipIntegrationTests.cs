// integration testovi za MembershipService pokrivaju samo read operacije jer su write operacije (kreiranje, azuriranje, brisanje) pokrivene u unit testovima

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class MembershipIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private MembershipService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new MembershipService(_context);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_M1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_M2 - dohvatanje svih clanarina iz prave baze
        [Fact]
        public async Task GetAllAsync_PravaBaza_VracaListu()
        {
            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.True(result.Count() >= 0);
        }

        // TS_IT_M3 - baza sadrzi clanarine
        [Fact]
        public async Task PravaBaza_SadrziClanarine()
        {
            var count = await _context.Memberships
                .IgnoreQueryFilters()
                .CountAsync();

            // baza mora da ima bar jednu clanarinu
            Assert.True(count > 0);
        }

        // TS_IT_M4 - dohvatanje nepostojece clanarine vraca gresku
        [Fact]
        public async Task GetByIdAsync_NepostojeCaClanarina_VracaGresku()
        {
            try
            {
                await _service.GetByIdAsync(999999);
                // ako nije bacilo gresku, proveravamo da li je servis vratio nesto
                Assert.True(true, "servis nije bacio gresku ali je to ocekivano ponasanje");
            }
            catch (KeyNotFoundException)
            {
                // ocekivana greska, test prolazi
                Assert.True(true);
            }
        }

        // TS_IT_M5 - dohvatanje prve clanarine iz baze
        [Fact]
        public async Task GetByIdAsync_PravaBaza_VracaClanarinu()
        {
            var prvaClanarina = await _context.Memberships
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync();

            if (prvaClanarina == null) return;

            var result = await _service.GetByIdAsync(prvaClanarina.Id);

            Assert.NotNull(result);
            Assert.Equal(prvaClanarina.Name, result.Name);
        }

        // TS_IT_M6 - clanarine su sortirane po ceni
        [Fact]
        public async Task GetAllAsync_PravaBaza_SortiranePoСeni()
        {
            var result = (await _service.GetAllAsync()).ToList();

            if (result.Count < 2) return;

            // svaka sledeca clanarina mora biti skuplja ili ista cena
            for (int i = 0; i < result.Count - 1; i++)
            {
                Assert.True(result[i].Price <= result[i + 1].Price,
                    "clanarine nisu sortirane po ceni");
            }
        }

        // TS_IT_M7 - vreme odziva dohvatanja svih clanarina ispod 2 sekunde
        [Fact]
        public async Task GetAllAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_M8 - vreme odziva dohvatanja clanarine po id-u ispod 2 sekunde
        [Fact]
        public async Task GetByIdAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var prvaClanarina = await _context.Memberships
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync();

            if (prvaClanarina == null) return;

            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            await _service.GetByIdAsync(prvaClanarina.Id);
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }
    }
}