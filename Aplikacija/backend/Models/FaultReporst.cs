namespace TrenboloneAPI.Models
{
    public enum FaultStatus
    {
        Pending,
        Under_Review,
        Confirmed,
        Rejected,
        Fixed
    }

    public class FaultReports
    {
        [Key]
        public int ID { get; set; }

        public User? reported_by { get; set; }
        public int? created_by_user_id { get; set; }

        public required string fault_tittle { get; set; }
        public required string description { get; set; }
        public required string location { get; set; }
        public string? image_url { get; set; }

        public required FaultStatus fault_status { get; set; }
        public string? worker_note { get; set; }

        public required bool admin_notified { get; set; }
        public required bool is_fixed { get; set; }

        public required DateTime reported_at { get; set; }  
        public DateTime? fixed_at { get; set; }
        public bool is_deleted { get; set; }
        public DateTime? deleted_at { get; set; }
        public int? deleted_by_user_id { get; set; }
    }
}
