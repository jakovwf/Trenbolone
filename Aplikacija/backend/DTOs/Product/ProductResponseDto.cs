namespace TrenboloneAPI.DTOs
{
    public class ProductsResponseDto
    {
        public int Id { get; set; }
        public required string Name { get; set; }
        public required string Slug { get; set; }
        public required double Price { get; set; }
        public required int StockQuantity { get; set; }
        public required string ImageUrl { get; set; }
        public required bool IsActive { get; set; }
        public string? CategoryName { get; set; }
        public string? Description { get; set; }
        public bool? IsNew { get; set; }
        public int Sale { get; set; }
    }
}
