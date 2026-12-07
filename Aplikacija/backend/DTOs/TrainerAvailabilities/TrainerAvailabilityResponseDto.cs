namespace TrenboloneAPI.DTOs
{
   public class TrainerAvailabilityResponseDto
    {
        public int Id { get; set; }
        public int TrainerProfileId { get; set; }
        public string TrainerFullName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public bool IsAvailable { get; set; }
    } 
}
