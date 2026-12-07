namespace TrenboloneAPI.Models
{
    public class OrderItems
    {
        [Key]
        public int ID { get; set; }

        public  Orders? order_id { get; set; }
        public int? productID { get; set; }
        public Products? product { get; set; }
        public int? membershipID { get; set; }
        public Membership? membership { get; set; }

        public required int quantity { get; set; }

        public required double unit_price { get; set; }

        public required double total_price { get; set; }
    }
}
