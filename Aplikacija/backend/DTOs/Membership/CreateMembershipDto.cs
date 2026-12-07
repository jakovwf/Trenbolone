namespace TrenboloneAPI.DTOs
{
    public class CreateMembershipDto
    {
        [Required, MinLength(2), MaxLength(80)]
        public required string Name { get; set; }

        [Range(1, 3650)]
        public required int DurationDays { get; set; }

        [Range(0.01, 1_000_000)]
        public required double Price { get; set; }

        [Required, MinLength(5), MaxLength(1000)]
        public required string Description { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
