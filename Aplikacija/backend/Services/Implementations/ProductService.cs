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
    public class ProductService : IProductService
    {
        private readonly ProjContext _context;
        private readonly ICloudinaryService _cloudinaryService;

        public ProductService(ProjContext context, ICloudinaryService cloudinaryService)
        {
            _context           = context;
            _cloudinaryService = cloudinaryService;
        }

        public async Task<PagedResponseDto<ProductsResponseDto>> GetAllAsync(ProductQueryParams queryParams)
        {
            var page = queryParams.Page <= 0 ? 1 : queryParams.Page;
            var query = _context.Products
                .Include(p => p.product_categories)
                .Where(p => !p.is_deleted)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(queryParams.SearchTerm))
            {
                var searchTerm = $"%{queryParams.SearchTerm.Trim()}%";

                query = query.Where(p =>
                    EF.Functions.ILike(p.name, searchTerm) ||
                    EF.Functions.ILike(p.description, searchTerm) ||
                    (p.product_categories != null && EF.Functions.ILike(p.product_categories.name, searchTerm)));
            }

            if (queryParams.CategoryId.HasValue)
            {
                query = query.Where(p =>
                    p.product_categories != null &&
                    p.product_categories.ID == queryParams.CategoryId.Value);
            }

            if (queryParams.MinPrice.HasValue)
            {
                query = query.Where(p =>
                    p.price - (p.price / 100 * p.sale) >= queryParams.MinPrice.Value);
            }

            if (queryParams.MaxPrice.HasValue)
            {
                query = query.Where(p =>
                    p.price - (p.price / 100 * p.sale) <= queryParams.MaxPrice.Value);
            }

            if (queryParams.OnSale == true)
            {
                query = query.Where(p => p.sale > 0);
            }

            if (queryParams.IsNew == true)
            {
                query = query.Where(p => p.is_new);
            }

            var totalCount = await query.CountAsync();
            var activeCount = await query.CountAsync(product => product.is_active);
            var lowStockCount = await query.CountAsync(product => product.stock_quantity <= 5);
            query = ApplySorting(query, queryParams);

            var products = await query
                .Skip((page - 1) * queryParams.PageSize)
                .Take(queryParams.PageSize)
                .ToListAsync();

            return new PagedResponseDto<ProductsResponseDto>
            {
                Data       = products.Select(MapToResponseDto),
                Page       = page,
                PageSize   = queryParams.PageSize,
                TotalCount = totalCount,
                ActiveCount = activeCount,
                LowStockCount = lowStockCount,
                SearchTerm = queryParams.SearchTerm
            };
        }

        public async Task<ProductsResponseDto?> GetByIdAsync(int id)
        {
            var product = await _context.Products
                .Include(p => p.product_categories)
                .FirstOrDefaultAsync(p => p.ID == id);

            return product is null ? null : MapToResponseDto(product);
        }

        public async Task<ProductsResponseDto?> GetBySlugAsync(string slug)
        {
            var normalizedSlug = NormalizeSlug(slug);
            var product = await _context.Products
                .Include(p => p.product_categories)
                .Where(p => p.slug == normalizedSlug)
                .FirstOrDefaultAsync();

            return product is null ? null : MapToResponseDto(product);
        }

        private static IQueryable<Products> ApplySorting(
            IQueryable<Products> query,
            ProductQueryParams queryParams)
        {
            var isDescending = string.Equals(
                queryParams.SortDirection,
                "desc",
                StringComparison.OrdinalIgnoreCase);

            return queryParams.SortBy?.Trim().ToLower() switch
            {
                "name" => isDescending
                    ? query.OrderBy(p => p.stock_quantity <= 0).ThenByDescending(p => p.name)
                    : query.OrderBy(p => p.stock_quantity <= 0).ThenBy(p => p.name),
                "price" => isDescending
                    ? query.OrderBy(p => p.stock_quantity <= 0)
                        .ThenByDescending(p => p.price - (p.price / 100 * p.sale))
                    : query.OrderBy(p => p.stock_quantity <= 0)
                        .ThenBy(p => p.price - (p.price / 100 * p.sale)),
                "sale" => isDescending
                    ? query.OrderBy(p => p.stock_quantity <= 0).ThenByDescending(p => p.sale)
                    : query.OrderBy(p => p.stock_quantity <= 0).ThenBy(p => p.sale),
                "newest" => isDescending || string.IsNullOrWhiteSpace(queryParams.SortDirection)
                    ? query.OrderBy(p => p.stock_quantity <= 0)
                        .ThenByDescending(p => p.created_at)
                        .ThenByDescending(p => p.ID)
                    : query.OrderBy(p => p.stock_quantity <= 0)
                        .ThenBy(p => p.created_at)
                        .ThenBy(p => p.ID),
                _ => query.OrderBy(p => p.stock_quantity <= 0)
                    .ThenByDescending(p => p.created_at)
                    .ThenByDescending(p => p.ID)
            };
        }

        public async Task<ProductsResponseDto> CreateAsync(CreateProductDto dto, IFormFile? image)
        {
            string? imageUrl = null;
            var slug = NormalizeSlug(string.IsNullOrWhiteSpace(dto.Slug) ? dto.Name : dto.Slug);

            if (await _context.Products.AnyAsync(p => p.slug == slug))
                throw new InvalidOperationException("Product slug already exists.");

            if (image is not null)
                imageUrl = await _cloudinaryService.UploadImageAsync(image, "products");

            ProductCategories? category = null;
            if (dto.ProductCategoryId.HasValue)
            {
                category = await _context.ProductCategories.FindAsync(dto.ProductCategoryId.Value);
                if (category is null)
                    throw new KeyNotFoundException($"Product category with ID {dto.ProductCategoryId.Value} not found.");
            }

            var product = new Products
            {
                name               = dto.Name.Trim(),
                slug               = slug,
                description        = dto.Description.Trim(),
                price              = dto.Price,
                stock_quantity     = dto.StockQuantity,
                image_url          = imageUrl ?? dto.ImageUrl ?? string.Empty,
                is_active          = dto.IsActive,
                product_categories = category,
                is_deleted = false,
                is_new     = dto.IsNew
            };

            try
            {
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (DatabaseExceptionClassifier.IsConstraint(ex, "IX_Products_slug"))
            {
                throw new ConflictException("Product slug already exists.");
            }

            return MapToResponseDto(product);
        }

        public async Task<ProductsResponseDto?> UpdateAsync(int id, UpdateProductDto dto, IFormFile? image)
        {
            var product = await _context.Products
                .Include(p => p.product_categories)
                .FirstOrDefaultAsync(p => p.ID == id);

            if (product is null) return null;

            if (dto.Slug is not null)
            {
                var normalizedSlug = NormalizeSlug(dto.Slug);
                var exists = await _context.Products.AnyAsync(p => p.ID != id && p.slug == normalizedSlug);
                if (exists)
                    throw new InvalidOperationException("Product slug already exists.");
                product.slug = normalizedSlug;
            }

            if (image is not null)
            {
                var oldImageUrl = product.image_url;
                var newImageUrl = await _cloudinaryService.UploadImageAsync(image, "products");

                product.image_url = newImageUrl;

                if (!string.IsNullOrWhiteSpace(oldImageUrl))
                    await _cloudinaryService.DeleteImageAsync(oldImageUrl);
            }

            if (dto.Name        is not null) product.name          = dto.Name.Trim();
            if (dto.Description is not null) product.description   = dto.Description.Trim();
            if (image is null && dto.ImageUrl is not null) product.image_url = dto.ImageUrl;
            if (dto.Price.HasValue)          product.price         = dto.Price.Value;
            if (dto.StockQuantity.HasValue)  product.stock_quantity = dto.StockQuantity.Value;
            if (dto.IsActive.HasValue)       product.is_active     = dto.IsActive.Value;
            if (dto.IsNew.HasValue) product.is_new = dto.IsNew.Value;

            if (dto.ProductCategoryId.HasValue)
            {
                product.product_categories = await _context.ProductCategories
                    .FindAsync(dto.ProductCategoryId.Value);
                if (product.product_categories is null)
                    throw new KeyNotFoundException($"Product category with ID {dto.ProductCategoryId.Value} not found.");
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (DatabaseExceptionClassifier.IsConstraint(ex, "IX_Products_slug"))
            {
                throw new ConflictException("Product slug already exists.");
            }

            return MapToResponseDto(product);
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product is null) return false;

            product.is_deleted = true;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<ProductsResponseDto>> GetByCategoryAsync(int categoryId)
        {
            var products = await _context.Products
                .Include(p => p.product_categories)
                .Where(p => p.product_categories != null && p.product_categories.ID == categoryId)
                .ToListAsync();

            return products.Select(MapToResponseDto);
        }

        public async Task<IEnumerable<ProductsResponseDto>> SearchAsync(string query)
        {
            var normalizedQuery = query.Trim().ToLower();

            var products = await _context.Products
                .Include(p => p.product_categories)
                .Where(p =>
                    p.name.ToLower().Contains(normalizedQuery) ||
                    p.slug.ToLower().Contains(normalizedQuery) ||
                    (p.product_categories != null && p.product_categories.name.ToLower().Contains(normalizedQuery)))
                .ToListAsync();

            return products.Select(MapToResponseDto);
        }

        public async Task<bool> ToggleActiveAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product is null) return false;

            product.is_active = !product.is_active;
            await _context.SaveChangesAsync();
            return true;
        }

        private static ProductsResponseDto MapToResponseDto(Products product) => new()
        {
            Id           = product.ID,
            Name         = product.name,
            Slug         = product.slug,
            Price        = product.price,
            StockQuantity = product.stock_quantity,
            ImageUrl     = product.image_url,
            IsActive     = product.is_active,
            CategoryName = product.product_categories?.name,
            Sale         = product.sale,
            Description  = product.description,
            IsNew        = product.is_new
        };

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
