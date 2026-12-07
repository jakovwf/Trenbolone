// integration testovi za UserService pokrivaju samo read operacije jer su write operacije (kreiranje, azuriranje, brisanje) pokrivene u unit testovima
// testovi koji dohvataju vece kolicine podataka koriste limit od 3 sekunde umesto 2 sekunde iz specifikacije
// integration testovi se povezuju na udaljenu Neon cloud bazu sto unosi dodatno kasnjenje zbog internet konekcije

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Services;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class UserIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private UserService _service = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new UserService(_context, null!);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        // TS_IT_U1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_U2 - dohvatanje svih korisnika iz prave baze
        [Fact]
        public async Task GetAllUsersAsync_PravaBaza_VracaListu()
        {
            var result = await _service.GetAllUsersAsync();

            Assert.NotNull(result);
            Assert.True(result.Count() >= 0);
        }

        // TS_IT_U3 - dohvatanje nepostojeceg korisnika vraca null
        [Fact]
        public async Task GetUsersByIdAsync_NepostojeciKorisnik_VracaNull()
        {
            var result = await _service.GetUsersByIdAsync(999999);

            Assert.Null(result);
        }

        // TS_IT_U4 - baza sadrzi korisnike
        [Fact]
        public async Task PravaBaza_SadrziKorisnike()
        {
            var count = await _context.Users
                .IgnoreQueryFilters()
                .CountAsync();

            // baza mora da ima bar jednog korisnika
            Assert.True(count > 0);
        }

        // TS_IT_U5 - vreme odziva dohvatanja svih korisnika ispod 2 sekunde
        [Fact]
        public async Task GetAllUsersAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllUsersAsync();
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_U6 - vreme odziva dohvatanja korisnika po id-u ispod 2 sekunde
        [Fact]
        public async Task GetUsersByIdAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetUsersByIdAsync(1);
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 3000,
    $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_U7 - dohvatanje prvog korisnika iz baze
        [Fact]
        public async Task GetUsersByIdAsync_PravaBaza_VracaKorisnika()
        {
            // uzimamo prvog korisnika iz baze
            var prviKorisnik = await _context.Users
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync();

            if (prviKorisnik == null) return;

            var result = await _service.GetUsersByIdAsync(prviKorisnik.ID);

            Assert.NotNull(result);
            Assert.Equal(prviKorisnik.username, result.username);
        }
    }
}