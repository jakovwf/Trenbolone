using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.CloudinaryTests
{
    public class CloudinaryAdvancedTests
    {
        // pomocna metoda koja simulira logiku izvlacenja public_id iz URL-a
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

        // pomocna metoda koja simulira validaciju foldera
        private bool IsValidFolder(string folder)
        {
            var dozvoljeni = new[] { "products", "users", "trainers" };
            return dozvoljeni.Contains(folder);
        }

        // scenario: parsiranje vise razlicitih URL-ova, svi ispravni
        [Fact]
        public void ParseViseUrl_SviIspravniPublicIdi()
        {
            var testSlucajevi = new[]
            {
                (url: "https://res.cloudinary.com/dkdgy6r9c/image/upload/v123/products/protein.jpg",
                 ocekivani: "products/protein"),
                (url: "https://res.cloudinary.com/dkdgy6r9c/image/upload/v456/users/avatar.png",
                 ocekivani: "users/avatar"),
                (url: "https://res.cloudinary.com/dkdgy6r9c/image/upload/v789/trainers/trener1.jpg",
                 ocekivani: "trainers/trener1")
            };

            foreach (var (url, ocekivani) in testSlucajevi)
            {
                var publicId = ExtractPublicId(url);
                Assert.Equal(ocekivani, publicId);
            }
        }

        // scenario: parsiranje URL-ova sa razlicitim ekstenzijama
        [Fact]
        public void ParseUrl_RazliciteEkstenzije_EkstenzijaNijeUPublicId()
        {
            var ekstenzije = new[] { ".jpg", ".png", ".gif", ".webp", ".jpeg" };

            foreach (var ext in ekstenzije)
            {
                var url = $"https://res.cloudinary.com/dkdgy6r9c/image/upload/v123/products/slika{ext}";
                var publicId = ExtractPublicId(url);

                Assert.NotNull(publicId);
                Assert.DoesNotContain(ext, publicId);
            }
        }

        // scenario: nevalidni URL-ovi vracaju null
        [Fact]
        public void ParseNevalidnihUrl_SviVracajuNull()
        {
            var nevalidni = new[]
            {
                "",
                "   ",
                null!
            };

            foreach (var url in nevalidni)
            {
                var publicId = ExtractPublicId(url);
                Assert.Null(publicId);
            }
        }

        // scenario: URL bez upload segmenta vraca null
        [Fact]
        public void ParseUrl_BezUploadSegmenta_VracaNull()
        {
            var urlovi = new[]
            {
                "https://res.cloudinary.com/dkdgy6r9c/image/fetch/products/protein.jpg",
                "https://res.cloudinary.com/dkdgy6r9c/image/private/products/protein.jpg",
                "https://example.com/products/protein.jpg"
            };

            foreach (var url in urlovi)
            {
                var publicId = ExtractPublicId(url);
                Assert.Null(publicId);
            }
        }

        // scenario: validacija dozvoljenih foldera
        [Fact]
        public void ValidacijaFoldera_DozvoljeniFolderiProlaze()
        {
            var dozvoljeni = new[] { "products", "users", "trainers" };

            foreach (var folder in dozvoljeni)
            {
                Assert.True(IsValidFolder(folder),
                    $"folder '{folder}' treba biti validan");
            }
        }

        // scenario: validacija nedozvoljenih foldera
        [Fact]
        public void ValidacijaFoldera_NedozvoljeniFolderiNeProlaze()
        {
            var nedozvoljeni = new[] { "admin", "temp", "test", "", "random" };

            foreach (var folder in nedozvoljeni)
            {
                Assert.False(IsValidFolder(folder),
                    $"folder '{folder}' ne treba biti validan");
            }
        }

        // scenario: folder struktura se cuva u public_id za sve dozvoljene foldere
        [Fact]
        public void FolderStruktura_SacuvanaUPublicId_ZaSveFoldere()
        {
            var folderi = new[] { "products", "users", "trainers" };

            foreach (var folder in folderi)
            {
                var url = $"https://res.cloudinary.com/dkdgy6r9c/image/upload/v123/{folder}/slika.jpg";
                var publicId = ExtractPublicId(url);

                Assert.NotNull(publicId);
                Assert.StartsWith($"{folder}/", publicId);
            }
        }

        // scenario: kompletan ciklus - validacija foldera, parsiranje url-a, provera public_id
        [Fact]
        public void KompleksanScenario_ValidacijaFoldera_ParseUrl_ProveriPublicId()
        {
            // simuliramo upload u products folder
            var folder = "products";
            var fileName = "whey-protein";
            var extension = ".jpg";
            var version = "v1234567890";

            Assert.True(IsValidFolder(folder));

            // simuliramo generisani URL nakon uploada
            var generisaniUrl = $"https://res.cloudinary.com/dkdgy6r9c/image/upload/{version}/{folder}/{fileName}{extension}";

            // parsiramo public_id
            var publicId = ExtractPublicId(generisaniUrl);

            Assert.NotNull(publicId);
            Assert.Equal($"{folder}/{fileName}", publicId);
            Assert.DoesNotContain(extension, publicId);
            Assert.StartsWith($"{folder}/", publicId);
        }
    }
}