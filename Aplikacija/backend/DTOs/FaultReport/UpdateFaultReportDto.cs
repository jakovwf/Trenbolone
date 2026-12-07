using TrenboloneAPI.Models;

namespace TrenboloneAPI.DTOs
{
    public class UpdateFaultReportDto
    {
        public required FaultStatus FaultStatus { get; set; }

        [MaxLength(1000)]
        public string? WorkerNote { get; set; }
    }
}
