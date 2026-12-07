using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.ProductTests
{
    [Collection("Integration")]
    public class ProductAdvancedTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedProductIds = new();
        private readonly List<int> _insertedCategoryIds = new();
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;
            _context = new ProjContext(options);
            await _context.Database.OpenConnectionAsync();
        }

        public async Task DisposeAsync()
        {
            if (_insertedProductIds.Any())
            {
                var products = await _context.Products
                    .IgnoreQueryFilters()
                    .Where(p => _insertedProductIds.Contains(p.ID))
                    .ToListAsync();
                _context.Products.RemoveRange(products);
                await _context.SaveChangesAsync();
            }

            if (_insertedCategoryIds.Any())
            {
                var categories = await _context.ProductCategories
                    .IgnoreQueryFilters()
                    .Where(c => _insertedCategoryIds.Contains(c.ID))
                    .ToListAsync();
                _context.ProductCategories.RemoveRange(categories);
                await _context.SaveChangesAsync();
            }

            await _context.DisposeAsync();
        }

        private async Task<Products> CreateTestProduct(string name, double price = 1000, bool isActive = true)
        {
            var product = new Products
            {
                name = name,
                slug = $"test-{Guid.NewGuid()}",
                description = "opis",
                price = price,
                stock_quantity = 10,
                image_url = "http://test.com/slika.jpg",
                is_active = isActive,
                is_deleted = false,
                is_new = true
            };
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            _insertedProductIds.Add(product.ID);
            return product;
        }

        // scenario: kreiraj proizvod, dohvati ga, proveri da postoji, obrisi, proveri da ne postoji
        [Fact]
        public async Task KreirajDohvatiObrisiProizvod_KompleksanScenario()
        {
            var product = await CreateTestProduct("Whey Protein");

            var service = new ProductService(_context, null!);

            var dohvacen = await service.GetByIdAsync(product.ID);
            Assert.NotNull(dohvacen);
            Assert.Equal("Whey Protein", dohvacen.Name);

            await service.SoftDeleteAsync(product.ID);

            var obrisan = await service.GetByIdAsync(product.ID);
            Assert.Null(obrisan);
        }

        // scenario: kreiraj vise proizvoda, pretraži, proveri tacnost rezultata
        [Fact]
        public async Task KreirajViseProizvoda_PretraziProveriRezultate()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await CreateTestProduct($"WheyProtein-{uniqueTag}");
            await CreateTestProduct($"Kreatin-{uniqueTag}");
            await CreateTestProduct($"WheyIsolate-{uniqueTag}");

            var service = new ProductService(_context, null!);

            var rezultat = await service.SearchAsync($"Whey");
            Assert.True(rezultat.Count(p => p.Name.Contains($"Whey") && p.Name.Contains(uniqueTag)) == 2);

            var rezultat2 = await service.SearchAsync($"Kreatin-{uniqueTag}");
            Assert.Single(rezultat2);
        }

        // scenario: toggle active dva puta, proveri da se vratio na pocetno stanje
        [Fact]
        public async Task ToggleActive_DvaToggle_VracaNaPocetnoStanje()
        {
            var product = await CreateTestProduct("Protein", isActive: true);

            var service = new ProductService(_context, null!);

            await service.ToggleActiveAsync(product.ID);
            var posleToggle1 = await _context.Products.IgnoreQueryFilters()
                .FirstAsync(p => p.ID == product.ID);
            Assert.False(posleToggle1.is_active);

            await service.ToggleActiveAsync(product.ID);
            var posleToggle2 = await _context.Products.IgnoreQueryFilters()
                .FirstAsync(p => p.ID == product.ID);
            Assert.True(posleToggle2.is_active);
        }

        // scenario: paginacija kroz vise stranica, proveri da su podaci ispravni
        [Fact]
        public async Task Paginacija_KrozViseStranica_SviPodaciIspravni()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            for (int i = 0; i < 25; i++)
                await CreateTestProduct($"Proizvod-{uniqueTag}-{i}");

            var service = new ProductService(_context, null!);

            // brojimo direktno iz baze, ne kroz servis
            var nasihUkupno = await _context.Products
                .Where(p => p.name.Contains(uniqueTag) && !p.is_deleted)
                .CountAsync();
            Assert.Equal(25, nasihUkupno);

            // proveravamo da paginacija radi ispravno globalno
            var stranica1 = await service.GetAllAsync(
                new TrenboloneAPI.DTOs.ProductQueryParams { Page = 1, PageSize = 10 });
            Assert.Equal(10, stranica1.Data.Count());

            var stranica2 = await service.GetAllAsync(
                new TrenboloneAPI.DTOs.ProductQueryParams { Page = 2, PageSize = 10 });
            Assert.Equal(10, stranica2.Data.Count());

            var stranica3 = await service.GetAllAsync(
                new TrenboloneAPI.DTOs.ProductQueryParams { Page = 3, PageSize = 10 });
            Assert.True(stranica3.Data.Count() >= 5);
        }

        // scenario: kreiraj proizvod u kategoriji, dohvati po kategoriji, obrisi, proveri
        [Fact]
        public async Task KreirajUKategoriji_DohvatiPoKategoriji_ObrisiProveri()
        {
            var kategorija = new ProductCategories
            {
                name = $"Suplementi-{Guid.NewGuid()}",
                slug = $"suplementi-{Guid.NewGuid()}",
                is_deleted = false
            };
            _context.ProductCategories.Add(kategorija);
            await _context.SaveChangesAsync();
            _insertedCategoryIds.Add(kategorija.ID);

            var proizvod = new Products
            {
                name = "Whey Protein",
                slug = $"whey-{Guid.NewGuid()}",
                description = "opis",
                price = 1000,
                stock_quantity = 10,
                image_url = "http://test.com/slika.jpg",
                is_active = true,
                is_deleted = false,
                is_new = true,
                product_categories = kategorija
            };
            _context.Products.Add(proizvod);
            await _context.SaveChangesAsync();
            _insertedProductIds.Add(proizvod.ID);

            var service = new ProductService(_context, null!);

            var uKategoriji = await service.GetByCategoryAsync(kategorija.ID);
            Assert.Single(uKategoriji);

            await service.SoftDeleteAsync(proizvod.ID);

            var posleBrisanja = await service.GetByCategoryAsync(kategorija.ID);
            Assert.Empty(posleBrisanja);
        }

        // scenario: soft delete ne brise fizicki, proizvod ostaje u bazi
        [Fact]
        public async Task SoftDelete_ProizvodOstajeUBazi_SamoJeOznakenKaoObrisan()
        {
            var product = await CreateTestProduct("Test Protein");

            var service = new ProductService(_context, null!);

            await service.SoftDeleteAsync(product.ID);

            var normalanUpit = await service.GetByIdAsync(product.ID);
            Assert.Null(normalanUpit);

            var uBazi = await _context.Products
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.ID == product.ID);
            Assert.NotNull(uBazi);
            Assert.True(uBazi.is_deleted);
        }
    }
}