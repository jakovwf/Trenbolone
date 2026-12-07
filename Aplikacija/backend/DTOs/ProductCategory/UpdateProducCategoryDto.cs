namespace TrenboloneAPI.DTOs
{
    public class UpdateProductCategoryDto
    {
        [MinLength(2), MaxLength(80)]
        public string? Name { get; set; }

        [MaxLength(100)]
        public string? Slug { get; set; }
    }
}
