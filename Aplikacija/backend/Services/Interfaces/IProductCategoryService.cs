using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface IProductCategoryService
    {
        Task<IEnumerable<ProductCategoriesResponseDto>> GetAllAsync();
        Task<ProductCategoriesResponseDto> GetByIdAsync(int id);
        Task<ProductCategoriesResponseDto> CreateAsync(CreateProductCategoriesDto dto);
        Task<ProductCategoriesResponseDto> UpdateAsync(int id, UpdateProductCategoryDto dto);
        Task<bool> SoftDeleteAsync(int id);
    }
}