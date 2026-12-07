namespace TrenboloneAPI.DTOs
{
    public class CreatePaymentIntentDto
    {
        [Range(1, int.MaxValue)]
        public int OrderId { get; set; }
    }
}
