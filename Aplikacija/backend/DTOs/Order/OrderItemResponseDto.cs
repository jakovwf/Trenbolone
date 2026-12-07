namespace TrenboloneAPI.DTOs
{
    public class OrderItemResponseDto
    {
        public int Id { get; set; }
        public int? ProductId { get; set; }
        public string? ProductName { get; set; }
        public int? MembershipId { get; set; }
        public string? MembershipName { get; set; }
        public int Quantity { get; set; }
        public double UnitPrice { get; set; }
        public double TotalPrice { get; set; }
    }
}