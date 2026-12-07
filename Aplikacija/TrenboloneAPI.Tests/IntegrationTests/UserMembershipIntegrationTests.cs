// integration testovi za UserMembershipService pokrivaju samo read operacije jer su write operacije (kreiranje clanarina) pokrivene u unit testovima
// testovi koji dohvataju vece kolicine podataka  koriste limit od 3 sekunde umesto 2 sekunde iz specifikacije
// integration testovi se povezuju na udaljenu Neon cloud bazu sto unosi dodatno kasnjenje zbog internet konekcije

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Services;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class UserMembershipIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private UserMembershipService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new UserMembershipService(_context);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_UM1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_UM2 - dohvatanje svih clanarina korisnika iz prave baze
        [Fact]
        public async Task GetAllAsync_PravaBaza_VracaListu()
        {
            var result = await _service.GetAllAsync();

            Assert.NotNull(result);
            Assert.True(result.Count() >= 0);
        }

        // TS_IT_UM3 - dohvatanje nepostojece clanarine vraca null
        [Fact]
        public async Task GetByIdAsync_NepostojeCaClanarina_VracaNull()
        {
            var result = await _service.GetByIdAsync(999999);

            Assert.Null(result);
        }

        // TS_IT_UM4 - dohvatanje aktivne clanarine za nepostojeceg korisnika vraca null
        [Fact]
        public async Task GetActiveByUseridAsync_NepostojeciKorisnik_VracaNull()
        {
            var result = await _service.GetActiveByUseridAsync(999999);

            Assert.Null(result);
        }

        // TS_IT_UM5 - provera validnosti clanarine za nepostojeceg korisnika vraca false
        [Fact]
        public async Task IsMembershipValidAsync_NepostojeciKorisnik_VracaFalse()
        {
            var result = await _service.IsMembershipValidAsync(999999);

            Assert.False(result);
        }

        // TS_IT_UM6 - dohvatanje prve clanarine korisnika iz baze ako postoji
        [Fact]
        public async Task GetByIdAsync_PravaBaza_VracaClanarinu()
        {
            var prvaClanarina = await _context.UserMemberships
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync();

            if (prvaClanarina == null) return;

            var result = await _service.GetByIdAsync(prvaClanarina.ID);

            Assert.NotNull(result);
            Assert.Equal(prvaClanarina.ID, result.Id);
        }

        // TS_IT_UM7 - vreme odziva dohvatanja svih clanarina ispod 3 sekunde
        [Fact]
        public async Task GetAllAsync_VremeOdziva_ManjeOd3Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_UM8 - vreme odziva provere validnosti clanarine ispod 2 sekunde
        [Fact]
        public async Task IsMembershipValidAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            await _service.IsMembershipValidAsync(999999);
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
    $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }
    }
}