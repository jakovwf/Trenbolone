namespace TrenboloneAPI.Models
{
    public class GymAccessLogs
    {
        [Key]
        public int ID{get;set;}

        public required User user { get; set; }

        public required Boolean access_granted{get;set;}

        public string? denial_reason{get;set;}

        public required DateTime scanned_at{get;set;}
        public DateTime? exited_at { get; set; }
    }
}