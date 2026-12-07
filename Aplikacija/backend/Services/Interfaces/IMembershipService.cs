using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface IMembershipService
    {
        Task<IEnumerable<MembershipResponseDto>> GetAllAsync();
        Task<MembershipResponseDto?> GetByIdAsync(int id);
        Task<MembershipResponseDto> CreateAsync(CreateMembershipDto dto);
        Task<MembershipResponseDto?> UpdateAsync(int id, CreateMembershipDto dto);
        Task<bool> DeleteAsync(int id);
        Task<MembershipResponseDto?> ToggleActiveAsync(int id);
    }
}