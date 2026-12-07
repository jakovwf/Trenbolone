namespace TrenboloneAPI.Models
{
    public enum Order_Status
    {
        Pending,
        Confirmed,
        Delivered,
        Cancelled
    }
    public enum Delivery_Type
    {
        Home_Delivery,
        Gym_Pickup
    }


    public class Orders
    {
        [Key]
        public int ID { get; set; }

        public required string  order_number { get; set; }

        public required List<OrderItems> ordered_items { get; set; }

        public Order_Status order_status { get; set; }

        public Delivery_Type delivery_type { get; set; }
        public required string? payment_method{get;set;}
        public required User user { get; set; }
        public DateTime created_at { get; set; } = DateTime.UtcNow;
        public string? payment_intent_id { get; set; }
        public string? payment_status { get; set; }
        
    }
}
