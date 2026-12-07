namespace TrenboloneAPI.DTOs
{
    public class OrderResponseDto
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = null!;
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public List<OrderItemResponseDto> OrderItems { get; set; } = [];
        public string OrderStatus { get; set; } = null!;
        public string DeliveryType { get; set; } = null!;
        public string? PaymentMethod { get; set; }
        public double TotalPrice { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}