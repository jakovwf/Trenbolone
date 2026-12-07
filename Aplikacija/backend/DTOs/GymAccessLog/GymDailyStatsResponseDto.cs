namespace TrenboloneAPI.DTOs
{
    public class GymDailyStatsResponseDto
    {
        public DateTime StartDate { get; set; }
        public int Days { get; set; }
        public int[] DailyVisits { get; set; } = [];
    }
}