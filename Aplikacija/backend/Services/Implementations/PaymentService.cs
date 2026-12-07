using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Errors;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class PaymentService : IPaymentService
    {
        private readonly ProjContext _context;
        private const double RsdToEurRate = 117.0;
        private const double TaxRate = 0.02;

        public PaymentService(ProjContext context)
        {
            _context = context;
        }

        public async Task<PaymentIntentResponseDto> CreatePaymentIntentAsync(int orderId, int currentUserId, bool isAdmin)
        {
            var order = await _context.Orders
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.product)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.membership)
                .Include(o => o.user)
                .FirstOrDefaultAsync(o => o.ID == orderId);

            if (order is null)
                throw new KeyNotFoundException($"Order with ID {orderId} not found.");

            if (!isAdmin && order.user.ID != currentUserId)
                throw new UnauthorizedAccessException("You cannot create payment intent for another user's order.");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            if (_context.Database.IsRelational())
            {
                await _context.Database.ExecuteSqlInterpolatedAsync($@"SELECT pg_advisory_xact_lock({order.ID})");
            }
            _context.ChangeTracker.Clear();

            order = await _context.Orders
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.product)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.membership)
                .Include(o => o.user)
                .FirstOrDefaultAsync(o => o.ID == orderId);

            if (order is null)
                throw new KeyNotFoundException($"Order with ID {orderId} not found.");

            if (!isAdmin && order.user.ID != currentUserId)
                throw new UnauthorizedAccessException("You cannot create payment intent for another user's order.");

            if (order.order_status != Order_Status.Pending)
                throw new ConflictException("Payment intent can only be created for pending orders.");

            if (order.payment_status == "succeeded")
                throw new ConflictException("Order payment is already confirmed.");

            var subtotalAmountRsd = order.ordered_items?.Sum(oi => oi.total_price) ?? 0;
            var totalAmountRsd = subtotalAmountRsd + subtotalAmountRsd * TaxRate;

            if (totalAmountRsd <= 0)
                throw new ArgumentException($"Iznos narudžbe je 0.");

            var totalAmountEur = Math.Round(totalAmountRsd / RsdToEurRate, 2);

            if (totalAmountEur < 0.50)
                throw new ArgumentException($"Iznos {totalAmountEur} EUR je ispod Stripe minimuma (0.50 EUR).");

            var amountInCents = (long)(totalAmountEur * 100);

            if (order.payment_status == "pending" && !string.IsNullOrWhiteSpace(order.payment_intent_id))
            {
                var existingIntent = await new Stripe.PaymentIntentService().GetAsync(order.payment_intent_id);

                return new PaymentIntentResponseDto
                {
                    ClientSecret    = existingIntent.ClientSecret,
                    PaymentIntentId = existingIntent.Id,
                    AmountRsd       = totalAmountRsd,
                    AmountEur       = totalAmountEur,
                    Currency        = "eur"
                };
            }

            var options = new Stripe.PaymentIntentCreateOptions
            {
                Amount   = amountInCents,
                Currency = "eur",
                PaymentMethodTypes = new List<string> { "card" },
                Metadata = new Dictionary<string, string>
                {
                    { "order_id",     orderId.ToString() },
                    { "order_number", order.order_number },
                    { "user_id",      order.user.ID.ToString() }
                }
            };

            var service = new Stripe.PaymentIntentService();
            var intent  = await service.CreateAsync(options);

            order.payment_intent_id = intent.Id;
            order.payment_status    = "pending";
            try
            {
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException ex) when (DatabaseExceptionClassifier.IsConstraint(ex, "IX_Orders_payment_intent_id"))
            {
                throw new ConflictException("Payment intent is already linked to another order.");
            }

            return new PaymentIntentResponseDto
            {
                ClientSecret    = intent.ClientSecret,
                PaymentIntentId = intent.Id,
                AmountRsd       = totalAmountRsd,
                AmountEur       = totalAmountEur,
                Currency        = "eur"
            };
        }

        public async Task<bool> ConfirmPaymentAsync(string paymentIntentId, int currentUserId, bool isAdmin)
        {
            if (string.IsNullOrWhiteSpace(paymentIntentId))
                throw new ArgumentException("Payment intent ID is required.");

            var service = new Stripe.PaymentIntentService();
            var intent  = await service.GetAsync(paymentIntentId);

            if (intent.Status != "succeeded")
                return false;

            if (!intent.Metadata.TryGetValue("order_id", out var orderIdStr))
                return false;

            var orderId = int.Parse(orderIdStr);
            var order = await _context.Orders
                .Include(o => o.user)
                .Include(o => o.ordered_items)
                .ThenInclude(oi => oi.product)
                .FirstOrDefaultAsync(o => o.ID == orderId);

            if (order is null)
                return false;

            if (!isAdmin && order.user.ID != currentUserId)
                return false;

            await using var transaction = await _context.Database.BeginTransactionAsync();

            if (_context.Database.IsRelational())
            {
                await _context.Database.ExecuteSqlInterpolatedAsync($@"SELECT pg_advisory_xact_lock({orderId})");
            }
            _context.ChangeTracker.Clear();

            order = await _context.Orders
                .Include(o => o.user)
                .Include(o => o.ordered_items)
                .ThenInclude(oi => oi.membership)
                .FirstOrDefaultAsync(o => o.ID == orderId);

            if (order is null)
                return false;

            if (!isAdmin && order.user.ID != currentUserId)
                return false;

            if (order.payment_intent_id != paymentIntentId)
                return false;

            if (order.payment_status == "succeeded" && order.order_status == Order_Status.Confirmed)
                return true;

            if (order.order_status != Order_Status.Pending || order.payment_status != "pending")
                throw new ConflictException("Order cannot be confirmed from its current payment state.");

            var productItems = order.ordered_items
                .Where(oi => oi.productID.HasValue)
                .GroupBy(oi => oi.productID!.Value)
                .Select(group => new
                {
                    ProductId = group.Key,
                    Quantity = group.Sum(oi => oi.quantity)
                });

            foreach (var item in productItems)
            {
                var updatedRows = await _context.Database.ExecuteSqlInterpolatedAsync($@"
                    UPDATE ""Products""
                    SET stock_quantity = stock_quantity - {item.Quantity}
                    WHERE ""ID"" = {item.ProductId}
                      AND stock_quantity >= {item.Quantity}
                      AND is_deleted = FALSE
                      AND is_active = TRUE");

                if (updatedRows != 1)
                    throw new ConflictException("Product stock is no longer available.");
            }

            await GrantPurchasedMembershipsAsync(order);

            order.order_status      = Order_Status.Confirmed;
            order.payment_status    = "succeeded";

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return true;
        }

        private async Task GrantPurchasedMembershipsAsync(Orders order)
        {
            var membershipItems = order.ordered_items
                .Where(oi => oi.membershipID.HasValue)
                .ToList();

            if (membershipItems.Count == 0)
                return;

            var now = DateTime.UtcNow;
            var cursor = await _context.UserMemberships
                .Where(um =>
                    um.user_id == order.user.ID &&
                    um.payment_status == "paid" &&
                    um.end_date > now)
                .OrderByDescending(um => um.end_date)
                .Select(um => (DateTime?)um.end_date)
                .FirstOrDefaultAsync() ?? now;

            foreach (var item in membershipItems)
            {
                if (!item.membershipID.HasValue)
                    continue;

                var membershipId = item.membershipID.Value;
                var membership = item.membership;

                if (membership is null)
                {
                    membership = await _context.Memberships
                        .FirstOrDefaultAsync(m => m.Id == membershipId && !m.IsDeleted);
                }

                if (membership is null || !membership.IsActive)
                    throw new ConflictException("Membership is no longer available.");

                for (var i = 0; i < item.quantity; i++)
                {
                    var startDate = cursor;
                    var endDate = startDate.AddDays(membership.DurationDays);

                    _context.UserMemberships.Add(new UserMemberships
                    {
                        user_id        = order.user.ID,
                        membership_id  = membership.Id,
                        start_date     = startDate,
                        end_date       = endDate,
                        payment_method = order.payment_method,
                        payment_status = "paid"
                    });

                    cursor = endDate;
                }
            }
        }
    
    public async Task<bool> HandleFailedPaymentAsync(string paymentIntentId, int currentUserId, bool isAdmin)
    {
        var order = await _context.Orders
            .Include(o => o.user)
            .FirstOrDefaultAsync(o => o.payment_intent_id == paymentIntentId);

        if (order is null)
            return false;

        if (!isAdmin && order.user.ID != currentUserId)
            return false;

        if (order.payment_intent_id != paymentIntentId)
            return false;

        if (order.payment_status == "succeeded" || order.order_status == Order_Status.Confirmed)
            throw new ConflictException("Successful payment cannot be marked as failed.");

        order.payment_status = "failed";
        order.order_status   = Order_Status.Cancelled;
        await _context.SaveChangesAsync();

        return true;
    }
}
}
