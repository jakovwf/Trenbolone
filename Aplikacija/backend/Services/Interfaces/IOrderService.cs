using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface IOrderService
    {
        Task<IEnumerable<OrderResponseDto>> GetAllAsync();
        Task<OrderResponseDto?> GetByIdAsync(int id);
        Task<IEnumerable<OrderResponseDto>> GetByUserIdAsync(int userId);
        Task<OrderResponseDto> CreateAsync(CreateOrderDto dto);
        Task<OrderResponseDto?> UpdateStatusAsync(int id, Order_Status status);
    }
}