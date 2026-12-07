namespace TrenboloneAPI.DTOs
{
    public class GymAccessLogResponseDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public DateTime ScannedAt { get; set; }
        public bool AccessGranted { get; set; }
        public string? DenialReason { get; set; }
        public DateTime? ExitedAt { get; set; } // DODATO
    }
}