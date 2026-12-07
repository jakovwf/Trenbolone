// integration testovi za ProductService koji se povezuju na pravu Neon bazu podataka, testovi koji pisu u bazu (kreiranje, brisanje, toggle)
// koriste jedinstvene nazive i slugove kako bi se izbeglo mesanje sa postojecim podacima i svaki test koji doda podatak ga i brise u DisposeAsync


using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class ProductIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private ProductService _service = null!;
        private readonly List<int> _insertedIds = new();
        // pokretanje pre svakog testa
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new ProductService(_context, null!);
        }

        // ciscenje nakon svakog testa, brisemo samo ono sto smo mi dodali
        public async Task DisposeAsync()
        {
            foreach (var id in _insertedIds)
            {
                var p = await _context.Products
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x => x.ID == id);
                if (p != null)
                    _context.Products.Remove(p);
            }
            await _context.SaveChangesAsync();
            await _context.DisposeAsync();
        }

        private Products CreateTestProduct(string name = "Integration Test Proizvod")
        {
            return new Products
            {
                name = name,
                slug = $"integration-test-{Guid.NewGuid()}",
                description = "opis za integration test",
                price = 1500,
                stock_quantity = 5,
                image_url = "http://test.com/slika.jpg",
                is_active = true,
                is_deleted = false,
                is_new = true
            };
        }

        // TS_IT1 - dohvatanje svih proizvoda iz prave baze
        [Fact]
        public async Task GetAllAsync_PravaBaza_VracaListu()
        {
            var queryParams = new TrenboloneAPI.DTOs.ProductQueryParams
            {
                Page = 1,
                PageSize = 10
            };

            var result = await _service.GetAllAsync(queryParams);

            Assert.NotNull(result);
            Assert.True(result.TotalCount >= 0);
        }

        // TS_IT2 - dodajemo proizvod u pravu bazu i proveravamo da li je sacuvan
        [Fact]
        public async Task CreateAsync_DodavanjeUPravuBazu_ProizvodJeSacuvan()
        {
            var proizvod = CreateTestProduct("Integration Whey Protein");
            _context.Products.Add(proizvod);
            await _context.SaveChangesAsync();
            _insertedIds.Add(proizvod.ID);

            var result = await _service.GetByIdAsync(proizvod.ID);

            Assert.NotNull(result);
            Assert.Equal("Integration Whey Protein", result.Name);
        }

        // TS_IT3 - soft delete u pravoj bazi
        [Fact]
        public async Task SoftDeleteAsync_PravaBaza_ProizvodOznakenKaoObrisan()
        {
            var proizvod = CreateTestProduct("Za Brisanje");
            _context.Products.Add(proizvod);
            await _context.SaveChangesAsync();
            _insertedIds.Add(proizvod.ID);

            await _service.SoftDeleteAsync(proizvod.ID);

            var result = await _context.Products
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.ID == proizvod.ID);

            Assert.NotNull(result);
            Assert.True(result.is_deleted);
        }

        // TS_IT4 - toggle active u pravoj bazi
        [Fact]
        public async Task ToggleActiveAsync_PravaBaza_MenjaStatus()
        {
            var proizvod = CreateTestProduct("Toggle Test");
            _context.Products.Add(proizvod);
            await _context.SaveChangesAsync();
            _insertedIds.Add(proizvod.ID);

            var pocetnoStanje = proizvod.is_active;
            await _service.ToggleActiveAsync(proizvod.ID);

            var result = await _context.Products
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.ID == proizvod.ID);

            Assert.NotEqual(pocetnoStanje, result!.is_active);
        }

        // TS_IT5 - pretraga u pravoj bazi
        [Fact]
        public async Task SearchAsync_PravaBaza_NalaziDodatiProizvod()
        {
            var uniqueName = $"UniqueTestProizvod{Guid.NewGuid()}";
            var proizvod = CreateTestProduct(uniqueName);
            _context.Products.Add(proizvod);
            await _context.SaveChangesAsync();
            _insertedIds.Add(proizvod.ID);

            var result = await _service.SearchAsync(uniqueName);

            Assert.Single(result);
        }

        // TS_IT6 - dohvatanje po id-u iz prave baze
        [Fact]
        public async Task GetByIdAsync_PravaBaza_VracaTacanProizvod()
        {
            var proizvod = CreateTestProduct("GetById Test");
            _context.Products.Add(proizvod);
            await _context.SaveChangesAsync();
            _insertedIds.Add(proizvod.ID);

            var result = await _service.GetByIdAsync(proizvod.ID);

            Assert.NotNull(result);
            Assert.Equal(proizvod.ID, result.Id);
        }

        // TS_IT7 - dohvatanje po slug-u iz prave baze
        [Fact]
        public async Task GetBySlugAsync_PravaBaza_VracaTacanProizvod()
        {
            var proizvod = CreateTestProduct("Slug Test");
            _context.Products.Add(proizvod);
            await _context.SaveChangesAsync();
            _insertedIds.Add(proizvod.ID);

            var result = await _service.GetBySlugAsync(proizvod.slug);

            Assert.NotNull(result);
            Assert.Equal(proizvod.slug, result.Slug);
        }

        // TS_IT8 - vreme odziva prave baze mora biti ispod 2 sekunde
        [Fact]
        public async Task GetAllAsync_PravaBaza_VremeOdzivaManjeOd2Sekunde()
        {
            var queryParams = new TrenboloneAPI.DTOs.ProductQueryParams
            {
                Page = 1,
                PageSize = 10
            };

            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            var result = await _service.GetAllAsync(queryParams);
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms, limit je 2000ms");
        }
    }
}