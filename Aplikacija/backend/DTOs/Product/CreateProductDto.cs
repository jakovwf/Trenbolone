namespace TrenboloneAPI.DTOs
{
    public class CreateProductDto
    {
        [Required, MinLength(2), MaxLength(120)]
        public required string Name { get; set; }

        [MaxLength(140)]
        [RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "Slug must be lowercase words separated by single dashes.")]
        public string? Slug { get; set; }

        [Required, MinLength(10), MaxLength(2000)]
        public required string Description{get;set;}

        [Range(0.01, 1_000_000)]
        public required double Price { get; set; }

        [Range(0, 1_000_000)]
        public required int StockQuantity { get; set; }

        [Url, MaxLength(1000)]
        public string? ImageUrl { get; set; }

        public required bool IsActive { get; set; }

        [Range(1, int.MaxValue)]
        public int? ProductCategoryId { get; set; }

        public required bool IsNew{get;set;}
    }
}

