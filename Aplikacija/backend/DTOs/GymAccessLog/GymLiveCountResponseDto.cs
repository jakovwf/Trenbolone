namespace TrenboloneAPI.DTOs
{
    public class GymLiveCountResponseDto
    {
        public int CurrentUsersInGym { get; set; }
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    }
}