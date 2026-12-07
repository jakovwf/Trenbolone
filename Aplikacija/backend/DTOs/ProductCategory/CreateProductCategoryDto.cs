namespace TrenboloneAPI.DTOs
{
    public class CreateProductCategoriesDto
    {
        [Required, MinLength(2), MaxLength(80)]
        public required string Name { get; set; }

        [Required, MaxLength(100)]
        public required string Slug { get; set; }
    }
}
