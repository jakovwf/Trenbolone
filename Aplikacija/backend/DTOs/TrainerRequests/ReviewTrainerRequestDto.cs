namespace TrenboloneAPI.DTOs
{
    public class ReviewTrainerRequestDto
    {
        [MaxLength(500, ErrorMessage = "Napomena moze imati najvise 500 karaktera.")]
        public string? Note { get; set; }
    }
}
