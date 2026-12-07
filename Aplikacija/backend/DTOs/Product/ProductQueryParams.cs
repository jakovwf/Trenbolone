namespace TrenboloneAPI.DTOs
{
    public class ProductQueryParams
    {
        private const int MaxPageSize = 100;
        private int _pageSize = 20;

        public int Page { get; set; } = 1;

        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = value <= 0 ? 20 : value > MaxPageSize ? MaxPageSize : value;
        }

        [MaxLength(120)]
        public string? SearchTerm{get;set;}
        public int? CategoryId { get; set; }
        public double? MinPrice { get; set; }
        public double? MaxPrice { get; set; }
        public bool? OnSale { get; set; }
        public bool? IsNew { get; set; }
        public string? SortBy { get; set; }
        public string? SortDirection { get; set; }
    }
}
