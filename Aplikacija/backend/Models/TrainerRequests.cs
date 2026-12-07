namespace TrenboloneAPI.Models
{
    public enum TrainerRequestStatus
    {
        Pending,
        Approved,
        Rejected
    }

    public class TrainerRequests
    {
        [Key]
        public int ID { get; set; }

        public int userID { get; set; }
        public User user { get; set; } = null!;

        public TrainerRequestStatus status { get; set; } = TrainerRequestStatus.Pending;

        public required string bio { get; set; }
        public List<string> Specializations { get; set; } = new();
        public List<string> Certifications { get; set; } = new();
        public string? message { get; set; }
        public string? admin_note { get; set; }

        public int? reviewed_byID { get; set; }
        public User? reviewed_by { get; set; }

        public DateTime created_at { get; set; } = DateTime.UtcNow;
        public DateTime? reviewed_at { get; set; }
    }
}
