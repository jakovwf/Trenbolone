namespace TrenboloneAPI.DTOs
{
    public class CreateTrainerRequestDto
    {
        [Required(ErrorMessage = "Bio je obavezan.")]
        [MinLength(20, ErrorMessage = "Bio mora imati najmanje 20 karaktera.")]
        [MaxLength(1200, ErrorMessage = "Bio moze imati najvise 1200 karaktera.")]
        public required string Bio { get; set; }

        public List<string> Specializations { get; set; } = new();

        public List<string> Certifications { get; set; } = new();

        [MaxLength(500, ErrorMessage = "Poruka moze imati najvise 500 karaktera.")]
        public string? Message { get; set; }
    }
}
