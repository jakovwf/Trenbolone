public class UserMemberships
{
    [Key]
    public int ID { get; set; }

    public int user_id { get; set; }
    public User? user { get; set; }

    [ForeignKey("membership")]        // eksplicitno reci EF-u koji FK pripada kojoj navigaciji
    public int? membership_id { get; set; }
    public Membership? membership { get; set; }

    public required DateTime start_date { get; set; }
    public required DateTime end_date { get; set; }
    public string? payment_method { get; set; }
    public string? payment_status { get; set; }
}