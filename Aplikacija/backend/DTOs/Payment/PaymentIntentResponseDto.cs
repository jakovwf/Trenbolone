namespace TrenboloneAPI.DTOs
{
    public class PaymentIntentResponseDto
    {
        public string ClientSecret { get; set; } = string.Empty;
        public string PaymentIntentId { get; set; } = string.Empty;
        public double AmountRsd { get; set; }
        public double AmountEur { get; set; }
        public string Currency { get; set; } = "eur";
    }
}