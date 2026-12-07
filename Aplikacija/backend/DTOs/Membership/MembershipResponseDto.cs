namespace TrenboloneAPI.DTOs
{
    public class MembershipResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public int DurationDays { get; set; }
        public double Price { get; set; }
        public string Description { get; set; } = null!;
        public bool IsActive { get; set; }
    }
}