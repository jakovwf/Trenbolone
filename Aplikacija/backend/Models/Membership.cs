using System.ComponentModel.DataAnnotations;

namespace TrenboloneAPI.Models
{
    public class Membership
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = null!;

        [Required]
        public int DurationDays { get; set; }

        [Required]
        public double Price { get; set; }

        [Required]
        public string Description { get; set; } = null!;

        public bool IsActive { get; set; } = true;
        public bool IsDeleted { get; set; } = false;

        public List<UserMemberships>? UserMemberships { get; set; }
    }
}