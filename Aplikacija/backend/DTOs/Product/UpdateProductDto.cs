namespace TrenboloneAPI.DTOs
{
    public class UpdateProductDto
    {
        [MinLength(2), MaxLength(120)]
        public string? Name { get; set; }

        [MaxLength(140)]
        [RegularExpression(@"^[a-z0-9]+(?:-[a-z0-9]+)*$", ErrorMessage = "Slug must be lowercase words separated by single dashes.")]
        public string? Slug { get; set; }

        [Range(0.01, 1_000_000)]
        public double? Price { get; set; }

        [Range(0, 1_000_000)]
        public int? StockQuantity { get; set; }
        public bool? IsActive { get; set; }

        [Range(1, int.MaxValue)]
        public int? ProductCategoryId { get; set; }

        [MinLength(10), MaxLength(2000)]
        public string? Description{get;set;}

        [Url, MaxLength(1000)]
        public string? ImageUrl { get; set; }
        public bool? IsNew{get;set;}
    }
}

