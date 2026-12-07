using System.ComponentModel.DataAnnotations;

namespace TrenboloneAPI.DTOs;

public class UpdateWorkerDto
{
    [Required]
    [MinLength(3)]
    [MaxLength(32)]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$")]
    public required string Username { get; set; }

    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public required string Email { get; set; }

    [MinLength(8)]
    [MaxLength(128)]
    public string? NewPassword { get; set; }

    [Required]
    [MinLength(2)]
    [MaxLength(80)]
    public required string FirstName { get; set; }

    [Required]
    [MinLength(2)]
    [MaxLength(80)]
    public required string LastName { get; set; }

    [Required]
    [MaxLength(32)]
    [RegularExpression(@"^\+?[0-9][0-9\s\-()]{6,30}$")]
    public required string PhoneNumber { get; set; }

    [MaxLength(200)]
    public string? Address { get; set; }
}
