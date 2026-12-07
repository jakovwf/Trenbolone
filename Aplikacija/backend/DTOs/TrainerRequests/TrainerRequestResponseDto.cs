namespace TrenboloneAPI.DTOs
{
    public class TrainerRequestResponseDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; } = null!;
        public string UserFullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PhoneNumber { get; set; } = null!;
        public string Status { get; set; } = null!;
        public string Bio { get; set; } = null!;
        public List<string> Specializations { get; set; } = new();
        public List<string> Certifications { get; set; } = new();
        public string? Message { get; set; }
        public string? AdminNote { get; set; }
        public int? ReviewedById { get; set; }
        public string? ReviewedByFullName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
    }
}
