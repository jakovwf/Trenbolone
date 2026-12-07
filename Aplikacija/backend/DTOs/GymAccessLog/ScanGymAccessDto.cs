namespace TrenboloneAPI.DTOs;

public sealed class ScanGymAccessDto : IValidatableObject
{
    [Required, MinLength(10), MaxLength(100)]
    public string? userQrCode { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(userQrCode))
            yield return new ValidationResult("QR code token is required.", [nameof(userQrCode)]);
    }
}
