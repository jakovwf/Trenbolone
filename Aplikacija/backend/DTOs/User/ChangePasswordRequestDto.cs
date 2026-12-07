using System.ComponentModel.DataAnnotations;

namespace TrenboloneAPI.DTOs
{
    public class ChangePasswordRequestDto
    {
        [Required(ErrorMessage = "Trenutna lozinka je obavezna.")]
        [MaxLength(128, ErrorMessage = "Trenutna lozinka može imati najviše 128 karaktera.")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nova lozinka je obavezna.")]
        [MinLength(8, ErrorMessage = "Nova lozinka mora imati najmanje 8 karaktera.")]
        [MaxLength(128, ErrorMessage = "Nova lozinka može imati najviše 128 karaktera.")]
        public string NewPassword { get; set; } = string.Empty;
    }
}
