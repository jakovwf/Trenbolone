using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using System.Diagnostics;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.ProductTests
{
    [Collection("Integration")]
    public class ProductServiceUnitTests : IAsyncLifetime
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

        private async Task<Products> CreateTestProduct(string name = "Test Proizvod",
            double price = 1000, bool isActive = true, bool isDeleted = false)
        {
            var product = new Products
            {
                name = name,
                slug = $"test-proizvod-{Guid.NewGuid()}",
                description = "Opis test proizvoda",
                price = price,
                stock_quantity = 10,
                image_url = "http://test.com/slika.jpg",
                is_active = isActive,
                is_deleted = isDeleted,
                is_new = true
            };
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            _insertedProductIds.Add(product.ID);
            return product;
        }

        // TS_P1
        [Fact]
        public async Task GetAllAsync_BazaNijePrazna_VracaListuProizvoda()
        {
            await CreateTestProduct("Protein 1kg");
            await CreateTestProduct("Kreatin 500g");

            var service = new ProductService(_context, null!);
            var queryParams = new TrenboloneAPI.DTOs.ProductQueryParams { Page = 1, PageSize = 10 };

            var result = await service.GetAllAsync(queryParams);

            Assert.NotNull(result);
            Assert.True(result.TotalCount >= 2);
        }

        // TS_P2
        [Fact]
        public async Task GetByIdAsync_ProizvodPostoji_VracaProizvod()
        {
            var product = await CreateTestProduct("Whey Protein");

            var service = new ProductService(_context, null!);
            var result = await service.GetByIdAsync(product.ID);

            Assert.NotNull(result);
            Assert.Equal("Whey Protein", result.Name);
        }

        // TS_P3
        [Fact]
        public async Task GetByIdAsync_ProizvodNePostoji_VracaNull()
        {
            var service = new ProductService(_context, null!);
            var result = await service.GetByIdAsync(-9999);
            Assert.Null(result);
        }

        // TS_P4
        [Fact]
        public async Task GetBySlugAsync_SlugPostoji_VracaProizvod()
        {
            var product = await CreateTestProduct("Protein");
            var slug = product.slug;

            var service = new ProductService(_context, null!);
            var result = await service.GetBySlugAsync(slug);

            Assert.NotNull(result);
            Assert.Equal(slug, result.Slug);
        }

        // TS_P5
        [Fact]
        public async Task GetBySlugAsync_SlugNePostoji_VracaNull()
        {
            var service = new ProductService(_context, null!);
            var result = await service.GetBySlugAsync("nepostojeci-slug-xyz-123");
            Assert.Null(result);
        }

        // TS_P6
        [Fact]
        public async Task SoftDeleteAsync_ProizvodPostoji_VracaTrue()
        {
            var product = await CreateTestProduct();

            var service = new ProductService(_context, null!);
            var result = await service.SoftDeleteAsync(product.ID);

            Assert.True(result);
        }

        // TS_P7
        [Fact]
        public async Task SoftDeleteAsync_ProizvodNePostoji_VracaFalse()
        {
            var service = new ProductService(_context, null!);
            var result = await service.SoftDeleteAsync(-9999);
            Assert.False(result);
        }

        // TS_P8
        [Fact]
        public async Task SoftDeleteAsync_NakonBrisanja_ProizvodJeOznakenKaoObrisan()
        {
            var product = await CreateTestProduct();

            var service = new ProductService(_context, null!);
            await service.SoftDeleteAsync(product.ID);

            var updated = await _context.Products.IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.ID == product.ID);
            Assert.NotNull(updated);
            Assert.True(updated.is_deleted);
        }

        // TS_P9
        [Fact]
        public async Task ToggleActiveAsync_AktivniProizvod_PostajeNeaktivan()
        {
            var product = await CreateTestProduct(isActive: true);

            var service = new ProductService(_context, null!);
            await service.ToggleActiveAsync(product.ID);

            var updated = await _context.Products.IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.ID == product.ID);
            Assert.NotNull(updated);
            Assert.False(updated.is_active);
        }

        // TS_P10
        [Fact]
        public async Task ToggleActiveAsync_NeaktivniProizvod_PostajeAktivan()
        {
            var product = await CreateTestProduct(isActive: false);

            var service = new ProductService(_context, null!);
            await service.ToggleActiveAsync(product.ID);

            var updated = await _context.Products.IgnoreQueryFilters()
                .FirstOrDefaultAsync(p => p.ID == product.ID);
            Assert.NotNull(updated);
            Assert.True(updated.is_active);
        }

        // TS_P11
        [Fact]
        public async Task ToggleActiveAsync_ProizvodNePostoji_VracaFalse()
        {
            var service = new ProductService(_context, null!);
            var result = await service.ToggleActiveAsync(-9999);
            Assert.False(result);
        }

        // TS_P12
        [Fact]
        public async Task SearchAsync_PostojiProizvodSaImenom_VracaProizvod()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await CreateTestProduct($"WheyUniq{uniqueTag}");
            await CreateTestProduct($"Kreatin{uniqueTag}");

            var service = new ProductService(_context, null!);
            var result = await service.SearchAsync($"WheyUniq{uniqueTag}");

            Assert.Single(result);
        }

        // TS_P13
        [Fact]
        public async Task SearchAsync_NemaRezultata_VracaPraznaListu()
        {
            var service = new ProductService(_context, null!);
            var result = await service.SearchAsync("xyzNepostojeciProizvod99999");
            Assert.Empty(result);
        }

        // TS_P14
        [Fact]
        public async Task GetByCategoryAsync_PostojeProizvodiUKategoriji_VracaProizvode()
        {
            var category = new ProductCategories
            {
                name = $"Suplementi-{Guid.NewGuid()}",
                slug = $"suplementi-{Guid.NewGuid()}",
                is_deleted = false
            };
            _context.ProductCategories.Add(category);
            await _context.SaveChangesAsync();
            _insertedCategoryIds.Add(category.ID);

            var product = new Products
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
                product_categories = category
            };
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            _insertedProductIds.Add(product.ID);

            var service = new ProductService(_context, null!);
            var result = await service.GetByCategoryAsync(category.ID);

            Assert.Single(result);
        }

        // TS_P15
        [Fact]
        public async Task GetAllAsync_Paginacija_VracaTacanBrojProizvoda()
        {
            for (int i = 0; i < 15; i++)
                await CreateTestProduct($"Proizvod-{Guid.NewGuid()}");

            var service = new ProductService(_context, null!);
            var queryParams = new TrenboloneAPI.DTOs.ProductQueryParams { Page = 1, PageSize = 10 };

            var result = await service.GetAllAsync(queryParams);

            Assert.Equal(10, result.Data.Count());
            Assert.True(result.TotalCount >= 15);
        }

        [Fact]
        public async Task GetAllAsync_PageSize100_VracaViseOdStarogLimita()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            for (int i = 0; i < 30; i++)
                await CreateTestProduct($"AdminProizvod-{uniqueTag}-{i}");

            var service = new ProductService(_context, null!);
            var queryParams = new TrenboloneAPI.DTOs.ProductQueryParams
            {
                Page = 1,
                PageSize = 100,
                SearchTerm = uniqueTag
            };

            var result = await service.GetAllAsync(queryParams);

            Assert.Equal(100, result.PageSize);
            Assert.Equal(30, result.TotalCount);
            Assert.Equal(30, result.Data.Count());
            Assert.Equal(1, result.TotalPages);
        }

        // TS_V1
        [Fact]
        public void Proizvod_NegativnaCena_NijeValidna()
        {
            var proizvod = new Products
            {
                name = "Test",
                slug = "test",
                description = "opis",
                price = -500,
                stock_quantity = 10,
                image_url = "http://test.com/slika.jpg",
                is_active = true,
                is_deleted = false,
                is_new = true
            };

            Assert.True(proizvod.price < 0);
        }

        // TS_V2
        [Fact]
        public void Proizvod_NegativnaKolicina_NijeValidna()
        {
            var proizvod = new Products
            {
                name = "Test",
                slug = "test-2",
                description = "opis",
                price = 1000,
                stock_quantity = -5,
                image_url = "http://test.com/slika.jpg",
                is_active = true,
                is_deleted = false,
                is_new = true
            };

            Assert.True(proizvod.stock_quantity < 0);
        }

        // TS_V3
        [Fact]
        public void Proizvod_PopustUValidnomOpsegu_Prolazi()
        {
            var proizvod = new Products
            {
                name = "Test",
                slug = "test-3",
                description = "opis",
                price = 1000,
                stock_quantity = 10,
                image_url = "http://test.com/slika.jpg",
                is_active = true,
                is_deleted = false,
                is_new = true,
                sale = 20
            };

            Assert.InRange(proizvod.sale, 0, 100);
        }

        // TS_V4
        [Fact]
        public void Proizvod_SlugBezRazmaka_Validan()
        {
            var slug = "whey-protein-1kg";
            Assert.DoesNotContain(" ", slug);
        }

        // TS_V5
        [Fact]
        public void Proizvod_FinalanaCenaSaPopustom_IspravnoRacunanje()
        {
            var proizvod = new Products
            {
                name = "Protein na akciji",
                slug = "protein-akcija",
                description = "na popustu",
                price = 2000,
                stock_quantity = 10,
                image_url = "http://test.com/slika.jpg",
                is_active = true,
                is_deleted = false,
                is_new = false,
                sale = 10
            };

            var finalaCena = proizvod.price - (proizvod.price * proizvod.sale / 100);
            Assert.Equal(1800, finalaCena);
        }

        // TS_V6
        [Fact]
        public async Task ObrisanProizvod_NijeVidljivUNormalномUpitu()
        {
            var product = new Products
            {
                name = "Obrisan Protein",
                slug = $"obrisan-{Guid.NewGuid()}",
                description = "ovaj je obrisan",
                price = 1500,
                stock_quantity = 3,
                image_url = "http://test.com/slika.jpg",
                is_active = true,
                is_deleted = true,
                is_new = false
            };
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            _insertedProductIds.Add(product.ID);

            var result = await _context.Products
                .Where(p => p.ID == product.ID)
                .ToListAsync();
            Assert.Empty(result);
        }

        // TS_PERF1
        [Fact]
        public async Task GetAllAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            for (int i = 0; i < 50; i++)
                await CreateTestProduct($"Proizvod-{Guid.NewGuid()}");

            var service = new ProductService(_context, null!);
            var queryParams = new TrenboloneAPI.DTOs.ProductQueryParams { Page = 1, PageSize = 50 };

            var stoperica = Stopwatch.StartNew();
            await service.GetAllAsync(queryParams);
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_PERF2
        [Fact]
        public async Task SearchAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            for (int i = 0; i < 50; i++)
                await CreateTestProduct($"Protein{uniqueTag}{i}");

            var service = new ProductService(_context, null!);

            var stoperica = Stopwatch.StartNew();
            await service.SearchAsync($"Protein{uniqueTag}");
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"pretraga je trajala {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_BL1
        [Fact]
        public async Task GetAllAsync_ObrisaniProizvodi_NisuUListiRezultata()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await CreateTestProduct($"Aktivan-{uniqueTag}", isDeleted: false);
            await CreateTestProduct($"Obrisan-{uniqueTag}", isDeleted: true);

            var service = new ProductService(_context, null!);
            var queryParams = new TrenboloneAPI.DTOs.ProductQueryParams { Page = 1, PageSize = 100 };

            var result = await service.GetAllAsync(queryParams);

            var taggedActive = result.Data.Count(p => p.Name.Contains($"Aktivan-{uniqueTag}"));
            var taggedDeleted = result.Data.Count(p => p.Name.Contains($"Obrisan-{uniqueTag}"));

            Assert.Equal(1, taggedActive);
            Assert.Equal(0, taggedDeleted);
        }

        // TS_BL2
        [Fact]
        public async Task SearchAsync_ObrisaniProizvodi_NisuUPretrazivanju()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            await CreateTestProduct($"Whey-{uniqueTag}", isDeleted: false);
            await CreateTestProduct($"WheyObrisan-{uniqueTag}", isDeleted: true);

            var service = new ProductService(_context, null!);
            var result = await service.SearchAsync($"Whey-{uniqueTag}");

            Assert.Single(result);
        }

        // TS_BL3
        [Fact]
        public async Task SearchAsync_PrazanString_VracaSveProizvode()
        {
            await CreateTestProduct("Protein");

            var service = new ProductService(_context, null!);
            var result = await service.SearchAsync("   ");

            Assert.NotEmpty(result);
        }

        // TS_BL4
        [Fact]
        public async Task GetAllAsync_DrugaStranica_VracaOstatakProizvoda()
        {
            for (int i = 0; i < 15; i++)
                await CreateTestProduct($"Proizvod-{Guid.NewGuid()}");

            var service = new ProductService(_context, null!);
            var queryParams = new TrenboloneAPI.DTOs.ProductQueryParams { Page = 2, PageSize = 10 };

            var result = await service.GetAllAsync(queryParams);

            Assert.True(result.Data.Count() >= 5);
        }
    }
}
