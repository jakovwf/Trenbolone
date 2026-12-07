namespace TrenboloneAPI.DTOs
{
    public class UpdateTrainerProfileDto
    {
        [Required, MinLength(20), MaxLength(2000)]
        public required string Bio { get; set; }

        [MaxLength(20)]
        public List<string> Specializations { get; set; } = new();

        [MaxLength(20)]
        public List<string> Certifications { get; set; } = new();
    }
}
