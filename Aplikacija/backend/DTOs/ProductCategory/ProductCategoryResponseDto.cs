namespace TrenboloneAPI.DTOs
{
    public class ProductCategoriesResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
    }
}