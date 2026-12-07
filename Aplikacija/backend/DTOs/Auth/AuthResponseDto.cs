namespace TrenboloneAPI.DTOs
{
    public class AuthResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;
        public UserResponseDto User { get; set; } = null!;
         public string RefreshToken { get; set; } = string.Empty;
    }
}