namespace TrenboloneAPI.DTOs
{
    public class CreateTrainerAvailabilityDto : IValidatableObject
    {
        [Range(1, int.MaxValue)]
        public int TrainerProfileId { get; set; }

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (EndTime <= StartTime)
                yield return new ValidationResult("EndTime must be after StartTime.", new[] { nameof(EndTime), nameof(StartTime) });
        }
    }
}
