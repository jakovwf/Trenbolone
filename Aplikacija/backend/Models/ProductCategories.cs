namespace TrenboloneAPI.Models
{
    public class ProductCategories
    {
        [Key]
        public int ID{get;set;}

        public required string name{get;set;}

        public required string slug{get;set;}

        public List<Products>?products_id{get;set;}

        public  bool is_deleted{get;set;}
    }
}