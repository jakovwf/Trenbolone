using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.ProductCategoryTests
{
    [Collection("Integration")]
    public class ProductCategoryAdvancedTests : IAsyncLifetime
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

        private async Task<ProductCategoriesResponseDto> CreateAndTrack(
            ProductCategoryService service, CreateProductCategoriesDto dto)
        {
            var result = await service.CreateAsync(dto);
            if (result != null) _insertedCategoryIds.Add(result.Id);
            return result!;
        }

        // scenario: kreiraj kategoriju, dohvati je, azuriraj, obrisi, proveri
        [Fact]
        public async Task KompleksanCiklus_KreirajAzurirajObrisiKategoriju()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var service = new ProductCategoryService(_context);

            var kreirana = await CreateAndTrack(service, new CreateProductCategoriesDto
            {
                Name = $"Suplementi{uniqueTag}",
                Slug = $"suplementi-{uniqueTag}"
            });
            Assert.NotNull(kreirana);

            var azurirana = await service.UpdateAsync(kreirana.Id, new UpdateProductCategoryDto
            {
                Name = $"Suplementi Premium{uniqueTag}",
                Slug = $"suplementi-premium-{uniqueTag}"
            });
            Assert.Equal($"Suplementi Premium{uniqueTag}", azurirana!.Name);
            Assert.Equal($"suplementi-premium-{uniqueTag}", azurirana.Slug);

            var obrisana = await service.SoftDeleteAsync(kreirana.Id);
            Assert.True(obrisana);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.GetByIdAsync(kreirana.Id));
        }

        // scenario: kreiraj vise kategorija, dohvati sve, obrisi jednu, proveri
        [Fact]
        public async Task KreirajViseKategorija_ObrisJednu_ProveriListu()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var service = new ProductCategoryService(_context);

            var kat1 = await CreateAndTrack(service, new CreateProductCategoriesDto
            {
                Name = $"Suplementi{uniqueTag}",
                Slug = $"suplementi-{uniqueTag}"
            });
            var kat2 = await CreateAndTrack(service, new CreateProductCategoriesDto
            {
                Name = $"Oprema{uniqueTag}",
                Slug = $"oprema-{uniqueTag}"
            });
            var kat3 = await CreateAndTrack(service, new CreateProductCategoriesDto
            {
                Name = $"Odeca{uniqueTag}",
                Slug = $"odeca-{uniqueTag}"
            });

            var sve = await service.GetAllAsync();
            var nasih = sve.Count(k => _insertedCategoryIds.Contains(k.Id));
            Assert.Equal(3, nasih);

            await service.SoftDeleteAsync(kat2.Id);

            var posle = await service.GetAllAsync();
            var nasihPosle = posle.Count(k => _insertedCategoryIds.Contains(k.Id));
            Assert.Equal(2, nasihPosle);
            Assert.DoesNotContain(posle, k => k.Id == kat2.Id);
        }

        // scenario: azuriranje samo naziva, slug ostaje isti
        [Fact]
        public async Task AzuriranjeNaziva_SlugOstajeIsti()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var service = new ProductCategoryService(_context);

            var kreirana = await CreateAndTrack(service, new CreateProductCategoriesDto
            {
                Name = $"Staro ime{uniqueTag}",
                Slug = $"staro-ime-{uniqueTag}"
            });

            var azurirana = await service.UpdateAsync(kreirana.Id, new UpdateProductCategoryDto
            {
                Name = $"Novo ime{uniqueTag}",
                Slug = null
            });

            Assert.Equal($"Novo ime{uniqueTag}", azurirana!.Name);
            Assert.Equal($"staro-ime-{uniqueTag}", azurirana.Slug);
        }

        // scenario: azuriranje samo sluga, naziv ostaje isti
        [Fact]
        public async Task AzuriranjeSluga_NazivOstajeIsti()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var service = new ProductCategoryService(_context);

            var kreirana = await CreateAndTrack(service, new CreateProductCategoriesDto
            {
                Name = $"Suplementi{uniqueTag}",
                Slug = $"stari-slug-{uniqueTag}"
            });

            var azurirana = await service.UpdateAsync(kreirana.Id, new UpdateProductCategoryDto
            {
                Name = null,
                Slug = $"novi-slug-{uniqueTag}"
            });

            Assert.Equal($"Suplementi{uniqueTag}", azurirana!.Name);
            Assert.Equal($"novi-slug-{uniqueTag}", azurirana.Slug);
        }

        // scenario: soft delete oznacava kategoriju kao obrisanu u bazi
        [Fact]
        public async Task SoftDelete_KategorijaJeObrisanaUBazi_AliFizickiPostoji()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var service = new ProductCategoryService(_context);

            var kreirana = await CreateAndTrack(service, new CreateProductCategoriesDto
            {
                Name = $"Test kategorija{uniqueTag}",
                Slug = $"test-kategorija-{uniqueTag}"
            });

            await service.SoftDeleteAsync(kreirana.Id);

            var uBazi = await _context.ProductCategories
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.ID == kreirana.Id);

            Assert.NotNull(uBazi);
            Assert.True(uBazi.is_deleted);
        }

        // scenario: azuriranje nepostojece kategorije baca gresku
        [Fact]
        public async Task AzuriranjeNepostojece_BacaGresku()
        {
            var service = new ProductCategoryService(_context);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.UpdateAsync(-9999, new UpdateProductCategoryDto
                {
                    Name = "Novo ime"
                }));
        }
    }
}