using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface IProductService
    {
        Task<PagedResponseDto<ProductsResponseDto>> GetAllAsync(ProductQueryParams queryParams);
        Task<ProductsResponseDto?> GetByIdAsync(int id);
        Task<ProductsResponseDto?> GetBySlugAsync(string slug);
        Task<ProductsResponseDto> CreateAsync(CreateProductDto dto, IFormFile? image);
        Task<ProductsResponseDto?> UpdateAsync(int id, UpdateProductDto dto, IFormFile? image);
        Task<bool> SoftDeleteAsync(int id);
        Task<IEnumerable<ProductsResponseDto>> GetByCategoryAsync(int categoryId);
        Task<IEnumerable<ProductsResponseDto>> SearchAsync(string query);
        Task<bool> ToggleActiveAsync(int id);
    }
}