using TrenboloneAPI.Models;

namespace TrenboloneAPI.DTOs
{
    public class FaultReportsResponseDto
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public string? UserName { get; set; }
        public string FaultTitle { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public FaultStatus FaultStatus { get; set; }
        public string? WorkerNote { get; set; }
        public bool AdminNotified { get; set; }
        public bool IsFixed { get; set; }
        public DateTime? FixedAt { get; set; }
        public DateTime? ReportedAt{get;set;}
    }
}