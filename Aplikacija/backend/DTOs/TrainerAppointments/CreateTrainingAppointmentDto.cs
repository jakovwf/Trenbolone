namespace TrenboloneAPI.DTOs
{
    public class CreateTrainingAppointmentDto
    {
        [Range(1, int.MaxValue)]
        public int TrainerAvailabilityId { get; set; }

        [Range(1, int.MaxValue)]
        public int UserId { get; set; }
    }
}
