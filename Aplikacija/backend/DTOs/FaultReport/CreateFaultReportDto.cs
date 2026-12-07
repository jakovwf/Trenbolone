namespace TrenboloneAPI.DTOs
{
    public class CreateFaultReportsDto
    {
        [Required, MinLength(3), MaxLength(120)]
        public required string FaultTitle { get; set; }

        [Required, MinLength(10), MaxLength(2000)]
        public required string Description { get; set; }

        [Required, MinLength(2), MaxLength(200)]
        public required string Location { get; set; }

        [Url, MaxLength(1000)]
        public string? ImageUrl { get; set; }
    }
}
