namespace TrenboloneAPI.DTOs
{
    public class CreateOrderDto
    {
        [Range(1, int.MaxValue)]
        public int UserId { get; set; }

        [Required, MinLength(1), MaxLength(100)]
        public required List<CreateOrderItemDto> OrderItems { get; set; }

        public Delivery_Type DeliveryType { get; set; }

        [Required, MaxLength(40)]
        public required string PaymentMethod { get; set; }
    }
}
