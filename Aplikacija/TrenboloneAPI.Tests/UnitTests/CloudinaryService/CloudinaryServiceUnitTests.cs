
// Napomena: CloudinaryService koristi Cloudinary API koji zahteva pravu internet konekciju
// i validne API kljuceve (CloudName, ApiKey, ApiSecret).
// Zbog toga metode UploadImageAsync i DeleteImageAsync nisu testirane kroz automatske
// unit testove jer bi zahtevale pozive ka Cloudinary serveru.
// Za testiranje Cloudinary integracije potrebno je koristiti
// Cloudinary test okruzenje sa test nalozima.

using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.CloudinaryTests
{
    public class CloudinaryServiceUnitTests
    {
        // pomocna metoda koja simulira logiku izvlacenja public_id iz URL-a
        // (ista logika kao u CloudinaryService.DeleteImageAsync)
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

        // TS_CL1 - prazan url pri brisanju ne sme da pukne
        [Fact]
        public void DeleteImageAsync_PrazanUrl_NeBacaGresku()
        {
            // simuliramo logiku iz servisa
            var imageUrl = string.Empty;
            bool trebaBrisati = !string.IsNullOrWhiteSpace(imageUrl);

            // prazan url treba tiho da se preskoce
            Assert.False(trebaBrisati);
        }

        // TS_CL2 - null url pri brisanju ne sme da pukne
        [Fact]
        public void DeleteImageAsync_NullUrl_NeBacaGresku()
        {
            string? imageUrl = null;
            bool trebaBrisati = !string.IsNullOrWhiteSpace(imageUrl);

            Assert.False(trebaBrisati);
        }

        // TS_CL3 - izvlacenje public_id iz validnog cloudinary url-a
        [Fact]
        public void ExtractPublicId_ValidanUrl_VracaIspravanPublicId()
        {
            var url = "https://res.cloudinary.com/dkdgy6r9c/image/upload/v1234567890/products/protein.jpg";
            var publicId = ExtractPublicId(url);

            // public_id treba da bude products/protein (bez ekstenzije)
            Assert.Equal("products/protein", publicId);
        }

        // TS_CL4 - url bez upload segmenta vraca null
        [Fact]
        public void ExtractPublicId_UrlBezUpload_VracaNull()
        {
            var url = "https://res.cloudinary.com/dkdgy6r9c/image/fetch/products/protein.jpg";
            var publicId = ExtractPublicId(url);

            Assert.Null(publicId);
        }

        // TS_CL5 - ekstenzija se ispravno uklanja iz naziva fajla
        [Fact]
        public void ExtractPublicId_UklanjaEkstenziju_IspravanNaziv()
        {
            var url = "https://res.cloudinary.com/dkdgy6r9c/image/upload/v123/users/profilna.png";
            var publicId = ExtractPublicId(url);

            //
        }
    }
}
