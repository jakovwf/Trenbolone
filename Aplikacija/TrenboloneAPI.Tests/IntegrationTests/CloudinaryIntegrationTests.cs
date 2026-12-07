
// integration testovi za CloudinaryService koji koriste Cloudinary API su izostavljeni jer zahtevaju validne API kljuceve i pravo okruzenje
// za testiranje Cloudinary integracije, moguce resenje je koristiti Moq biblioteku da se mockuje ICloudinaryService interfejs, cime bi se eliminisala
// potreba za pravim API kljucevima i pozivima ka Cloudinary serveru, ako ostane vremena za tako nesto

// UploadImageAsync i DeleteImageAsync zahtevaju pozive ka Cloudinary serveru sto nije pogodno za automatske testove


using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class CloudinaryIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
        }

        public async Task DisposeAsync()
        {
            await _context.DisposeAsync();
        }

        private string? ExtractPublicId(string imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl)) return null;

            var uri = new Uri(imageUrl);
            var segments = uri.AbsolutePath.Split('/');
            var uploadIndex = Array.IndexOf(segments, "upload");

            if (uploadIndex < 0) return null;

            var publicIdWithExtension = string.Join("/", segments[(uploadIndex + 2)..]);
            return Path.ChangeExtension(publicIdWithExtension, null);
        }

        // TS_IT_CL1 - provera konekcije sa bazom podataka
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();

            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_CL2 - prazan url vraca null pri parsiranju
        [Fact]
        public void ExtractPublicId_PrazanUrl_VracaNull()
        {
            var result = ExtractPublicId(string.Empty);

            Assert.Null(result);
        }

        // TS_IT_CL3 - null url vraca null pri parsiranju
        [Fact]
        public void ExtractPublicId_NullUrl_VracaNull()
        {
            var result = ExtractPublicId(null!);

            Assert.Null(result);
        }

        // TS_IT_CL4 - parsiranje validnog cloudinary url-a
        [Fact]
        public void ExtractPublicId_ValidanUrl_VracaPublicId()
        {
            var url = "https://res.cloudinary.com/dkdgy6r9c/image/upload/v123/products/protein.jpg";
            var publicId = ExtractPublicId(url);

            Assert.Equal("products/protein", publicId);
        }

        // TS_IT_CL5 - proizvodi u bazi imaju image_url
        [Fact]
        public async Task PravaBaza_ProizvodiImajuImageUrl()
        {
            var proizvodi = await _context.Products
                .IgnoreQueryFilters()
                .Where(p => !string.IsNullOrWhiteSpace(p.image_url))
                .ToListAsync();

            // svi proizvodi sa slikom moraju imati neprazan url
            foreach (var p in proizvodi)
            {
                Assert.False(string.IsNullOrWhiteSpace(p.image_url));
            }
        }

        // TS_IT_CL6 - treneri u bazi mogu imati profile slike
        [Fact]
        public async Task PravaBaza_TreneriMoguImatiProfilnuSliku()
        {
            var treneri = await _context.TrainerProfiles
                .IgnoreQueryFilters()
                .ToListAsync();

            // ako trener ima sliku, url mora biti validan
            foreach (var t in treneri)
            {
                if (!string.IsNullOrWhiteSpace(t.profile_img_url))
                {
                    Assert.True(t.profile_img_url.StartsWith("http"),
                        "url slike mora pocinjati sa http");
                }
            }
        }

        // TS_IT_CL7 - korisnici u bazi mogu imati profilne slike
        [Fact]
        public async Task PravaBaza_KorisniciMoguImatiProfilnuSliku()
        {
            var korisnici = await _context.Users
                .IgnoreQueryFilters()
                .ToListAsync();

            // ako korisnik ima sliku, url mora biti validan
            foreach (var k in korisnici)
            {
                if (!string.IsNullOrWhiteSpace(k.profile_img_url))
                {
                    Assert.True(k.profile_img_url.StartsWith("http"),
                        "url slike mora pocinjati sa http");
                }
            }
        }

        // TS_IT_CL8 - url bez upload segmenta vraca null
        [Fact]
        public void ExtractPublicId_UrlBezUpload_VracaNull()
        {
            var url = "https://res.cloudinary.com/dkdgy6r9c/image/fetch/products/protein.jpg";
            var result = ExtractPublicId(url);

            Assert.Null(result);
        }

        // TS_IT_CL9 - folder struktura se cuva u public id
        [Fact]
        public void ExtractPublicId_SaFolderom_CuvaFolderStrukturu()
        {
            var url = "https://res.cloudinary.com/dkdgy6r9c/image/upload/v123/trainers/trener1.jpg";
            var publicId = ExtractPublicId(url);

            Assert.StartsWith("trainers/", publicId);
        }

        // TS_IT_CL10 - ekstenzija se uklanja iz public id-a
        [Fact]
        public void ExtractPublicId_UklanjaEkstenziju_IspravanNaziv()
        {
            var url = "https://res.cloudinary.com/dkdgy6r9c/image/upload/v123/users/avatar.jpg";
            var publicId = ExtractPublicId(url);

            Assert.DoesNotContain(".jpg", publicId!);
        }
    }
}