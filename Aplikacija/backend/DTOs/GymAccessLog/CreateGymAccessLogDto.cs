namespace TrenboloneAPI.DTOs
{
    public class CreateGymAccessLogDto
    {
        [Required, MinLength(10), MaxLength(100)]
        public string? userQrCode { get; set; }

        // Kept for backwards compatibility; service uses server-side UTC time.
        public DateTime ScannedAt { get; set; } = DateTime.UtcNow;

        public bool AccessGranted { get; set; }

        [MaxLength(300)]
        public string? DenialReason { get; set; }
    }
}
