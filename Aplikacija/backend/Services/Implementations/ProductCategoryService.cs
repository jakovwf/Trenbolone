using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Errors;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class ProductCategoryService : IProductCategoryService
    {
        private readonly ProjContext _context;

        public ProductCategoryService(ProjContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ProductCategoriesResponseDto>> GetAllAsync()
        {
            var categories = await _context.ProductCategories
                .Where(pc => !pc.is_deleted)
                .ToListAsync();

            return categories.Select(MapToResponseDto);
        }

        public async Task<ProductCategoriesResponseDto> GetByIdAsync(int id)
        {
            var category = await _context.ProductCategories
                .FirstOrDefaultAsync(pc => pc.ID == id && !pc.is_deleted);

            if (category is null)
                throw new KeyNotFoundException($"Category with ID {id} not found.");

            return MapToResponseDto(category);
        }

        public async Task<ProductCategoriesResponseDto> CreateAsync(CreateProductCategoriesDto dto)
        {
            var slug = NormalizeSlug(string.IsNullOrWhiteSpace(dto.Slug) ? dto.Name : dto.Slug);

            var category = new ProductCategories
            {
                name = dto.Name.Trim(),
                slug = slug,
                is_deleted = false
            };

            try
            {
                _context.ProductCategories.Add(category);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (DatabaseExceptionClassifier.IsConstraint(ex, "IX_ProductCategories_slug"))
            {
                throw new ConflictException("Product category slug already exists.");
            }

            return MapToResponseDto(category);
        }

        public async Task<ProductCategoriesResponseDto> UpdateAsync(int id, UpdateProductCategoryDto dto)
        {
            var category = await _context.ProductCategories
                .FirstOrDefaultAsync(pc => pc.ID == id && !pc.is_deleted);

            if (category is null)
                throw new KeyNotFoundException($"Category with ID {id} not found.");

            if (dto.Name is not null)
                category.name = dto.Name.Trim();

            if (dto.Slug is not null)
                category.slug = NormalizeSlug(dto.Slug);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (DatabaseExceptionClassifier.IsConstraint(ex, "IX_ProductCategories_slug"))
            {
                throw new ConflictException("Product category slug already exists.");
            }

            return MapToResponseDto(category);
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            var category = await _context.ProductCategories
                .FirstOrDefaultAsync(pc => pc.ID == id && !pc.is_deleted);

            if (category is null)
                return false;

            category.is_deleted = true;
            await _context.SaveChangesAsync();

            return true;
        }

        private static ProductCategoriesResponseDto MapToResponseDto(ProductCategories pc)
        {
            return new ProductCategoriesResponseDto
            {
                Id        = pc.ID,
                Name      = pc.name,
                Slug      = pc.slug,
                IsDeleted = pc.is_deleted
            };
        }

        private static string NormalizeSlug(string value)
        {
            var normalized = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(normalized.Length);

            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    builder.Append(c);
            }

            var slug = Regex.Replace(builder.ToString().Normalize(NormalizationForm.FormC), @"[^a-z0-9]+", "-").Trim('-');
            slug = Regex.Replace(slug, "-{2,}", "-");

            if (string.IsNullOrWhiteSpace(slug))
                throw new ArgumentException("Slug cannot be empty.");

            return slug;
        }
    }
}
