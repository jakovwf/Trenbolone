using TrenboloneAPI.Services.Implementations.Interfaces;
using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface IUserMembershipService
    {
        Task<IEnumerable<UserMembershipResponseDto>>GetAllAsync();
        Task<UserMembershipResponseDto?>GetByIdAsync(int id);
        Task<UserMembershipResponseDto?>GetActiveByUseridAsync(int userId);
        Task<UserMembershipResponseDto>CreateAsync(CreateUserMembershipDto dto);

        Task<bool>IsMembershipValidAsync(int userId);
    }
}