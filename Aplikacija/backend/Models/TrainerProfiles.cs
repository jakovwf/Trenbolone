
namespace TrenboloneAPI.Models
{
    public class TrainerProfiles
    {
        [Key]
        public int ID { get; set; }

        [ForeignKey("user")]
        public int user_id { get; set; }
        public User user { get; set; } = null!;

        public required string bio { get; set; }
        public bool is_online { get; set; } = true;

        public List<string> Specializations { get; set; } = new();
        public List<string> Certifications { get; set; } = new();

        public bool is_deleted { get; set; }
        public string? profile_img_url{get;set;}
    }
}
