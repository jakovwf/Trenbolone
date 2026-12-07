namespace TrenboloneAPI.DTOs
{
    public class TrainingAppointmentResponseDto
    {
        public int Id { get; set; }
        public int TrainerAvailabilityId { get; set; }
        public int UserId { get; set; }
        public int TrainerUserId { get; set; }
        public string UserFullName { get; set; } = string.Empty;
        public string TrainerFullName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
    }
}

