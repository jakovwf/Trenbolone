namespace TrenboloneAPI.DTOs
{
    public class CreateUserMembershipDto
    {
        [Range(1, int.MaxValue)]
        public int UserId { get; set; }

        [Range(1, int.MaxValue)]
        public int MembershipId { get; set; }

        [Required, MaxLength(40)]
        public string PaymentMethod { get; set; } = "manual";

        [Required, MaxLength(40)]
        public string PaymentStatus { get; set; } = "paid";
        
    }
}
