using TrenboloneAPI.DTOs;
public interface IPaymentService
{
    Task<PaymentIntentResponseDto> CreatePaymentIntentAsync(int orderId, int currentUserId, bool isAdmin);
    Task<bool> ConfirmPaymentAsync(string paymentIntentId, int currentUserId, bool isAdmin);
    Task<bool> HandleFailedPaymentAsync(string paymentIntentId, int currentUserId, bool isAdmin);
}
