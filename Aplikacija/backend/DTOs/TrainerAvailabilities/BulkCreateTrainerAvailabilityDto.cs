namespace TrenboloneAPI.DTOs
{
    public class BulkCreateTrainerAvailabilityDto
    {
        [Range(1, int.MaxValue)]
        public int TrainerProfileId { get; set; }

        [Required]
        [MinLength(1)]
        [MaxLength(250)]
        public List<BulkTrainerAvailabilitySlotDto> Slots { get; set; } = [];
    }

    public class BulkTrainerAvailabilitySlotDto
    {
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
    }
}
