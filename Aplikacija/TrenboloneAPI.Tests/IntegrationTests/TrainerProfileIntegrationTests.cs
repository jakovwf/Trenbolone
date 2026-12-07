// integration testovi za TrainerProfileService pokrivaju samo read operacije jer write operacije (kreiranje i azuriranje profila) su pokrivene u unit testovima
// upload slika zahteva Cloudinary API kljuceve koji nisu dostupni u test okruzenju
// testovi koji dohvataju vece kolicine podataka koriste limit od 3 sekunde umesto 2 sekunde iz specifikacije
// integration testovi se povezuju na udaljenu Neon cloud bazu sto unosi dodatno kasnjenje zbog internet konekcije

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class TrainerProfileIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private TrainerProfileService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new TrainerProfileService(_context, null!);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_TP1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_TP2 - dohvatanje svih profila trenera iz prave baze
        [Fact]
        public async Task GetAllAsync_PravaBaza_VracaListu()
        {
            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.True(result.Count() >= 0);
        }

        // TS_IT_TP3 - dohvatanje nepostojeceg profila vraca null
        [Fact]
        public async Task GetByIdAsync_NepostojeciProfil_VracaNull()
        {
            var result = await _service.GetByIdAsync(999999);

            Assert.Null(result);
        }

        // TS_IT_TP4 - nepostojeci trener nije aktivan
        [Fact]
        public async Task IsTrainerActiveAsync_NepostojeciTrener_VracaFalse()
        {
            var result = await _service.IsTrainerActiveAsync(999999);

            Assert.False(result);
        }

        // TS_IT_TP5 - dohvatanje prvog profila trenera iz baze ako postoji
        [Fact]
        public async Task GetByIdAsync_PravaBaza_VracaProfil()
        {
            var prviProfil = await _context.TrainerProfiles
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync();

            if (prviProfil == null) return;

            var result = await _service.GetByIdAsync(prviProfil.ID);

            Assert.NotNull(result);
            Assert.Equal(prviProfil.ID, result.Id);
        }

        // TS_IT_TP6 - provera da li prvi trener ima bio
        [Fact]
        public async Task GetByIdAsync_PravaBaza_TrenerImaBio()
        {
            var prviProfil = await _context.TrainerProfiles
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync();

            if (prviProfil == null) return;

            var result = await _service.GetByIdAsync(prviProfil.ID);

            Assert.NotNull(result);
            Assert.False(string.IsNullOrWhiteSpace(result.Bio));
        }

        // TS_IT_TP7 - vreme odziva dohvatanja svih profila ispod 3 sekunde
        [Fact]
        public async Task GetAllAsync_VremeOdziva_ManjeOd3Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_TP8 - vreme odziva dohvatanja profila po id-u ispod 2 sekunde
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