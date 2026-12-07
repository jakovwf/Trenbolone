using TrenboloneAPI.DTOs;

namespace TrenboloneAPI.Services.Implementations.Interfaces
{
    public interface ITrainingAppointmentService
    {
        Task<IEnumerable<TrainingAppointmentResponseDto>> GetAllAsync();
        Task<IEnumerable<TrainingAppointmentResponseDto>> GetByUserIdAsync(int userId);
        Task<PagedTrainingAppointmentsResponseDto> GetByUserIdPagedAsync(int userId, int page, int pageSize);
        Task<IEnumerable<TrainingAppointmentResponseDto>> GetByTrainerIdAsync(int trainerProfileId);
        Task<TrainingAppointmentResponseDto?> GetByIdAsync(int id);
        Task<TrainingAppointmentResponseDto?> BookAsync(CreateTrainingAppointmentDto dto);
        Task<TrainingAppointmentResponseDto?> AcceptAsync(int id);
        Task<TrainingAppointmentResponseDto?> CompleteAsync(int id);
        Task<bool> CancelAsync(int id);
    }
}
