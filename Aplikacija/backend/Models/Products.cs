namespace TrenboloneAPI.Models
{
    public class Products
    {
        [Key]
        public int ID{get;set;}

        public required string name{get;set;}
        public required string slug{get;set;}
        public required string description{get;set;}

        public required double price{get;set;}

        [Range(0, 100)]
        public int sale { get; set; } = 0;

        public required int stock_quantity{get;set;}

        public required string image_url{get;set;}

        public required Boolean is_active{get;set;}

        public ProductCategories?product_categories{get;set;}

        public DateTime created_at { get; set; } = DateTime.UtcNow;
        public bool is_deleted{get;set;}

        public required bool is_new{get;set;}=true;

    }
}