namespace TrenboloneAPI.DTOs
{
    public class UpdateGymSettingsDto : IValidatableObject
    {
        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(600)]
        public string Description { get; set; } = string.Empty;

        [Required, MaxLength(240)]
        public string Address { get; set; } = string.Empty;

        [Required, MaxLength(80)]
        public string City { get; set; } = string.Empty;

        [Required, MaxLength(40)]
        public string Phone { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(254)]
        public string Email { get; set; } = string.Empty;

        [Required, RegularExpression(@"^\d{2}:\d{2}$")]
        public string OpenTime { get; set; } = string.Empty;

        [Required, RegularExpression(@"^\d{2}:\d{2}$")]
        public string CloseTime { get; set; } = string.Empty;

        [MaxLength(1200)]
        public string MapEmbedUrl { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!TimeOnly.TryParse(OpenTime, out var openTime))
                yield return new ValidationResult("Pocetak radnog vremena nije validan.", new[] { nameof(OpenTime) });

            if (!TimeOnly.TryParse(CloseTime, out var closeTime))
                yield return new ValidationResult("Kraj radnog vremena nije validan.", new[] { nameof(CloseTime) });

            if (TimeOnly.TryParse(OpenTime, out openTime) &&
                TimeOnly.TryParse(CloseTime, out closeTime) &&
                closeTime <= openTime)
            {
                yield return new ValidationResult("Kraj radnog vremena mora biti posle pocetka.", new[] { nameof(OpenTime), nameof(CloseTime) });
            }
        }
    }
}
