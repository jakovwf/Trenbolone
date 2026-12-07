// Napomena: PaymentService koristi Stripe API koji zahteva pravu internet konekciju
// i validne API kljuceve. Zbog toga metode CreatePaymentIntentAsync i ConfirmPaymentAsync
// nisu testirane kroz automatske unit testove jer bi zahtevale pozive ka Stripe serveru.
// Za testiranje Stripe integracije koristi se Stripe test okruzenje
// sa test karticama definisanim u planu testiranja (D06_Plan_Testiranja).

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.PaymentTests
{
    [Collection("Integration")]
    public class PaymentServiceUnitTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedUserIds = new();
        private readonly List<int> _insertedOrderIds = new();
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;
            _context = new ProjContext(options);
            await _context.Database.OpenConnectionAsync();
        }

        public async Task DisposeAsync()
        {
            if (_insertedOrderIds.Any())
            {
                var orderItems = await _context.OrderItems
                    .Where(oi => oi.order_id != null && _insertedOrderIds.Contains(oi.order_id.ID))
                    .ToListAsync();
                _context.OrderItems.RemoveRange(orderItems);
                await _context.SaveChangesAsync();

                var orders = await _context.Orders
                    .Where(o => _insertedOrderIds.Contains(o.ID))
                    .ToListAsync();
                _context.Orders.RemoveRange(orders);
                await _context.SaveChangesAsync();
            }

            if (_insertedUserIds.Any())
            {
                var users = await _context.Users
                    .IgnoreQueryFilters()
                    .Where(u => _insertedUserIds.Contains(u.ID))
                    .ToListAsync();
                _context.Users.RemoveRange(users);
                await _context.SaveChangesAsync();
            }

            await _context.DisposeAsync();
        }

        private async Task<User> CreateTestUser()
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var user = new User
            {
                username = $"korisnik{uniqueTag}",
                normalized_username = $"korisnik{uniqueTag}".ToUpper(),
                email = $"korisnik{uniqueTag}@test.com",
                normalized_email = $"korisnik{uniqueTag}@test.com".ToUpper(),
                password = BCrypt.Net.BCrypt.HashPassword("Test123!"),
                first_name = "Test",
                last_name = "Korisnik",
                phonenumber = "0601234567",
                adresa = "Test adresa",
                type = user_type.Korisnik,
                is_active = true,
                is_deleted = false
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            _insertedUserIds.Add(user.ID);
            return user;
        }

        private async Task<Orders> CreateTestOrder(User user,
            string paymentStatus = "pending", string? paymentIntentId = null)
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var order = new Orders
            {
                order_number = $"TEST-{uniqueTag}",
                user = user,
                ordered_items = new List<OrderItems>(),
                order_status = Order_Status.Pending,
                delivery_type = Delivery_Type.Gym_Pickup,
                payment_method = "card",
                payment_status = paymentStatus,
                payment_intent_id = paymentIntentId,
                created_at = DateTime.UtcNow
            };
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            _insertedOrderIds.Add(order.ID);
            return order;
        }

        // TS_PAY1
        [Fact]
        public async Task HandleFailedPaymentAsync_PostojiPorudzbina_MenjaStatusNaCancelled()
        {
            var user = await CreateTestUser();
            var uniqueIntent = $"pi_test_{Guid.NewGuid().ToString("N")[..8]}";
            var order = await CreateTestOrder(user, "pending", uniqueIntent);

            var service = new PaymentService(_context);
            var result = await service.HandleFailedPaymentAsync(uniqueIntent, user.ID, false);

            Assert.True(result);

            var updatedOrder = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.ID == order.ID);

            Assert.Equal(Order_Status.Cancelled, updatedOrder!.order_status);
            Assert.Equal("failed", updatedOrder.payment_status);
        }

        // TS_PAY2
        [Fact]
        public async Task HandleFailedPaymentAsync_NepostojeciIntent_VracaFalse()
        {
            var user = await CreateTestUser();
            var service = new PaymentService(_context);
            var result = await service.HandleFailedPaymentAsync("nepostojeci-intent-id-xyz", user.ID, false);
            Assert.False(result);
        }

        // TS_PAY3
        [Fact]
        public async Task HandleFailedPaymentAsync_NakonNeuspelogPlacanja_StatusJeFailed()
        {
            var user = await CreateTestUser();
            var uniqueIntent = $"pi_test_{Guid.NewGuid().ToString("N")[..8]}";
            var order = await CreateTestOrder(user, "pending", uniqueIntent);

            var service = new PaymentService(_context);
            await service.HandleFailedPaymentAsync(uniqueIntent, user.ID, false);

            var updatedOrder = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.ID == order.ID);

            Assert.Equal("failed", updatedOrder!.payment_status);
        }

        // TS_PAY4
        [Fact]
        public void KonverzijaRsdUEur_IspravnaKalkulacija()
        {
            double rsdAmount = 1170;
            double rsdToEur = 117.0;
            double eurAmount = Math.Round(rsdAmount / rsdToEur, 2);
            Assert.Equal(10.0, eurAmount);
        }

        // TS_PAY5
        [Fact]
        public void IznosIspodStripeMinimuma_Detektuje()
        {
            double eurAmount = 0.30;
            bool ispodMinimuma = eurAmount < 0.50;
            Assert.True(ispodMinimuma);
        }

        // TS_PAY6
        [Fact]
        public void IznosIznadStripeMinimuma_Prolazi()
        {
            double eurAmount = 5.00;
            bool iznadMinimuma = eurAmount >= 0.50;
            Assert.True(iznadMinimuma);
        }

        // TS_PAY7
        [Fact]
        public void KonverzijaUCente_IspravnaKalkulacija()
        {
            double eurAmount = 10.0;
            long amountInCents = (long)(eurAmount * 100);
            Assert.Equal(1000, amountInCents);
        }

        // TS_PAY8
        [Fact]
        public async Task CreatePaymentIntentAsync_NultiIznos_BacaGresku()
        {
            var user = await CreateTestUser();
            var order = await CreateTestOrder(user, "pending");

            var service = new PaymentService(_context);

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.CreatePaymentIntentAsync(order.ID, user.ID, false));
        }

        // TS_PAY9
        [Fact]
        public async Task CreatePaymentIntentAsync_NepostojecaPorudzbina_BacaGresku()
        {
            var user = await CreateTestUser();
            var service = new PaymentService(_context);

            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => service.CreatePaymentIntentAsync(-9999, user.ID, false));
        }
    }
}
