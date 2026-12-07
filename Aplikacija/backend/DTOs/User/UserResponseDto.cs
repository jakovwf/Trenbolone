namespace TrenboloneAPI.DTOs
{
    public class UserResponseDto
{
    public int Id { get; set; }
    public string username { get; set; } = null!;
    public string email { get; set; } = null!;
    public string first_name { get; set; } = null!;
    public string last_name { get; set; } = null!;
    public string phonenumber { get; set; } = null!;
    public string adresa { get; set; } = null!;
    public string? profile_img_url { get; set; }
    public string? qr_code_token { get; set; }
    public string type { get; set; } = null!;
    public bool is_active { get; set; }
    public DateTime created_at { get; set; }
    public UserMembershipDto? userMembership { get; set; }
}
}

