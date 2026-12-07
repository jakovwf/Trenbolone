namespace TrenboloneAPI.DTOs
{
    public class CreateOrderItemDto : IValidatableObject
    {
        [Range(1, int.MaxValue)]
        public int? ProductId { get; set; }

        [Range(1, int.MaxValue)]
        public int? MembershipId { get; set; }

        [Range(1, 1_000)]
        public int Quantity { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ProductId.HasValue == MembershipId.HasValue)
            {
                yield return new ValidationResult(
                    "Exactly one of ProductId or MembershipId must be provided.",
                    new[] { nameof(ProductId), nameof(MembershipId) });
            }
        }
    }
}
