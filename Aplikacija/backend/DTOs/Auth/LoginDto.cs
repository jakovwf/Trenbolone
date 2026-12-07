namespace TrenboloneAPI.DTOs
{
    public class LoginDto
    {
        [Required, MaxLength(254)]
        public required string usernameOrEmail { get; set; }

        [Required, MinLength(8), MaxLength(128)]
        public required string password { get; set; }
    }
}
