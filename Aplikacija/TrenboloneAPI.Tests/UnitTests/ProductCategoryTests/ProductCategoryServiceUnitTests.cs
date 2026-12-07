using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.ProductCategoryTests
{
    [Collection("Integration")]
    public class ProductCategoryServiceUnitTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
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

        private async Task<ProductCategories> CreateTestCategory(
            string name = "Suplementi", bool isDeleted = false)
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var category = new ProductCategories
            {
                name = name,
                slug = $"suplementi-{uniqueTag}",
                is_deleted = isDeleted
            };
            _context.ProductCategories.Add(category);
            await _context.SaveChangesAsync();
            _insertedCategoryIds.Add(category.ID);
            return category;
        }

        // TS_PC1
        [Fact]
        public async Task GetAllAsync_ImaKategorija_VracaListu()
        {
            await CreateTestCategory("Suplementi");
            await CreateTestCategory("Oprema");

            var service = new ProductCategoryService(_context);
            var result = await service.GetAllAsync();

            Assert.True(result.Count() >= 2);
        }

        // TS_PC2
        [Fact]
        public async Task GetAllAsync_ObrisanaKategorija_NijeUListi()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var aktivna = await CreateTestCategory($"Suplementi{uniqueTag}", isDeleted: false);
            var obrisana = await CreateTestCategory($"Obrisana{uniqueTag}", isDeleted: true);

            var service = new ProductCategoryService(_context);
            var result = await service.GetAllAsync();

            var nasihAktivnih = result.Count(c => c.Id == aktivna.ID);
            var nasihObrisanih = result.Count(c => c.Id == obrisana.ID);

            Assert.Equal(1, nasihAktivnih);
            Assert.Equal(0, nasihObrisanih);
        }

        // TS_PC3
        [Fact]
        public async Task GetByIdAsync_KategorijaPostoji_VracaKategoriju()
        {
            var category = await CreateTestCategory("Suplementi");

            var service = new ProductCategoryService(_context);
            var result = await service.GetByIdAsync(category.ID);

            Assert.NotNull(result);
            Assert.Equal("Suplementi", result.Name);
        }

        // TS_PC4
        [Fact]
        public async Task GetByIdAsync_KategorijaNePostoji_BacaGresku()
        {
            var service = new ProductCategoryService(_context);
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetByIdAsync(-9999));
        }

        // TS_PC5
        [Fact]
        public async Task CreateAsync_ValidniPodaci_KreiraKategoriju()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var service = new ProductCategoryService(_context);

            var dto = new CreateProductCategoriesDto
            {
                Name = $"Nova kategorija{uniqueTag}",
                Slug = $"nova-kategorija-{uniqueTag}"
            };

            var result = await service.CreateAsync(dto);
            if (result != null) _insertedCategoryIds.Add(result.Id);

            Assert.NotNull(result);
            Assert.Equal(dto.Name, result.Name);
            Assert.Equal(dto.Slug, result.Slug);
        }

        // TS_PC6
        [Fact]
        public async Task CreateAsync_NovaKategorija_NijeObrisana()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var service = new ProductCategoryService(_context);

            var dto = new CreateProductCategoriesDto
            {
                Name = $"Test kategorija{uniqueTag}",
                Slug = $"test-kategorija-{uniqueTag}"
            };

            var result = await service.CreateAsync(dto);
            if (result != null) _insertedCategoryIds.Add(result.Id);

            Assert.False(result!.IsDeleted);
        }

        // TS_PC7
        [Fact]
        public async Task UpdateAsync_KategorijaPostoji_AzuriraPodatke()
        {
            var category = await CreateTestCategory("Staro ime");
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];

            var service = new ProductCategoryService(_context);
            var dto = new UpdateProductCategoryDto
            {
                Name = $"Novo ime{uniqueTag}",
                Slug = $"novo-ime-{uniqueTag}"
            };

            var result = await service.UpdateAsync(category.ID, dto);

            Assert.NotNull(result);
            Assert.Equal(dto.Name, result.Name);
            Assert.Equal(dto.Slug, result.Slug);
        }

        // TS_PC8
        [Fact]
        public async Task UpdateAsync_KategorijaNePostoji_BacaGresku()
        {
            var service = new ProductCategoryService(_context);
            var dto = new UpdateProductCategoryDto { Name = "Novo ime" };
            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(-9999, dto));
        }

        // TS_PC9
        [Fact]
        public async Task UpdateAsync_SamoNaziv_SlugOstajeIsti()
        {
            var category = await CreateTestCategory("Staro ime");
            var originalSlug = category.slug;

            var service = new ProductCategoryService(_context);
            var dto = new UpdateProductCategoryDto
            {
                Name = "Novo ime",
                Slug = null
            };

            var result = await service.UpdateAsync(category.ID, dto);

            Assert.Equal(originalSlug, result!.Slug);
        }

        // TS_PC10
        [Fact]
        public async Task SoftDeleteAsync_KategorijaPostoji_VracaTrue()
        {
            var category = await CreateTestCategory();

            var service = new ProductCategoryService(_context);
            var result = await service.SoftDeleteAsync(category.ID);

            Assert.True(result);
        }

        // TS_PC11
        [Fact]
        public async Task SoftDeleteAsync_KategorijaNePostoji_VracaFalse()
        {
            var service = new ProductCategoryService(_context);
            var result = await service.SoftDeleteAsync(-9999);
            Assert.False(result);
        }

        // TS_PC12
        [Fact]
        public async Task SoftDeleteAsync_NakonBrisanja_KategorijaJeObrisana()
        {
            var category = await CreateTestCategory();

            var service = new ProductCategoryService(_context);
            await service.SoftDeleteAsync(category.ID);

            var updated = await _context.ProductCategories
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.ID == category.ID);

            Assert.True(updated!.is_deleted);
        }
    }
}