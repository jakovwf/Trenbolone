namespace TrenboloneAPI.Models
{
    public class TrainerAvailabilities
    {
        [Key]
        public int ID { get; set; }

        public int trainerProfileID { get; set; }
        public TrainerProfiles trainerProfile { get; set; } = null!;

        public required DateTime start_time { get; set; }
        public required DateTime end_time { get; set; }
        public bool is_available { get; set; } = true;
        public bool is_deleted { get; set; } = false;
    }
}
