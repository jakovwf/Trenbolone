namespace TrenboloneAPI.Models
{

    public enum user_type
    {
        Admin,
        Korisnik,
        Trener,
        Radnik
    }

    public class User
    {
        [Key]
        public int ID{get;set;}

        public required string username{get;set;}
        public required string normalized_username { get; set; }

        public required string email{get;set;}
        public required string normalized_email { get; set; }
        public required string password { get; set; }

        public required string first_name{get;set;}
        public required string last_name{get;set;}

        public required string phonenumber{get;set;}

        public string? adresa{get;set;} = string.Empty;

        public  string? qr_code_token{get;set;}

        public string?profile_img_url{get;set;}

        public Boolean is_active{get;set;}=true;

        public DateTime created_at{get;set;}=DateTime.UtcNow;

        public DateTime updated_at{get;set;}=DateTime.UtcNow;

        public required user_type type{get;set;}

        public List<UserMemberships>? user_memberships { get; set; }

        public  bool is_deleted{get;set;}


    }
}
