namespace TrenboloneAPI.Models
{
    public enum AppointmentStatus
    {
        Zakazano,
        Prihvaceno,
        Otkazano,
        Zavrseno
    }

    public class TrainingAppointments
    {
        [Key]
        public int ID { get; set; }

        public int trainerAvailabilityID { get; set; }
        public TrainerAvailabilities trainerAvailability { get; set; } = null!;

        public int userID { get; set; }
        public User user { get; set; } = null!;

        public AppointmentStatus status { get; set; } = AppointmentStatus.Zakazano;
        public DateTime created_at { get; set; } = DateTime.UtcNow;
        public DateTime? cancelled_at { get; set; }
    }
}
