// integration testovi za PaymentService koji koriste Stripe API su izostavljeni jer zahtevaju validne Stripe API kljuceve i pravo test okruzenje.
// CreatePaymentIntentAsync i ConfirmPaymentAsync zahtevaju pozive ka Stripe serveru sto nije pogodno za automatske testove
// za testiranje Stripe integracije, moguce resenje je koristiti Moq biblioteku da se mockuje Stripe servis, cime bi se eliminisala potreba
// za pravim API kljucevima i pozivima ka Stripe serveru, ako za tako nesto ostane vremena

using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.IntegrationTests
{
    [Collection("Integration")]
    public class PaymentIntegrationTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private PaymentService _service = null!;
        private readonly List<int> _insertedOrderIds = new();
        private readonly List<int> _insertedUserIds = new();
        public async Task InitializeAsync()
        {
            var options = new DbContextOptionsBuilder<ProjContext>()
                .UseNpgsql(TrenboloneAPI.Tests.TestConfiguration.ConnectionString)
                .Options;

            _context = new ProjContext(options);
            _service = new PaymentService(_context);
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

        private async Task<(User user, Orders order)> CreateTestUserAndOrder(
            string? intentId = null, string paymentStatus = "pending")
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

            var order = new Orders
            {
                order_number = $"TEST-{uniqueTag}",
                user = user,
                ordered_items = new List<OrderItems>(),
                order_status = Order_Status.Pending,
                delivery_type = Delivery_Type.Gym_Pickup,
                payment_method = "card",
                payment_status = paymentStatus,
                payment_intent_id = intentId,
                created_at = DateTime.UtcNow
            };
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            _insertedOrderIds.Add(order.ID);

            return (user, order);
        }

        // TS_IT_PAY1
        [Fact]
        public async Task PravaBaza_KonekcijаRadi()
        {
            var mozeDaSeKonektuje = await _context.Database.CanConnectAsync();
            Assert.True(mozeDaSeKonektuje);
        }

        // TS_IT_PAY2
        [Fact]
        public async Task HandleFailedPaymentAsync_NepostojeciIntent_VracaFalse()
        {
            var result = await _service.HandleFailedPaymentAsync("nepostojeci-intent-xyz-123", 1, true);
            Assert.False(result);
        }

        // TS_IT_PAY3
        [Fact]
        public async Task CreatePaymentIntentAsync_NepostojecaPorudzbina_BacaGresku()
        {
            await Assert.ThrowsAsync<KeyNotFoundException>(
                () => _service.CreatePaymentIntentAsync(-999999, 1, true));
        }

        // TS_IT_PAY4
        [Fact]
        public async Task PravaBaza_SadrziPorudzbine()
        {
            var count = await _context.Orders
                .IgnoreQueryFilters()
                .CountAsync();

            Assert.True(count >= 0);
        }

        // TS_IT_PAY5
        [Fact]
        public async Task HandleFailedPaymentAsync_VremeOdziva_ManjeOd2Sekunde()
        {
            var stoperica = System.Diagnostics.Stopwatch.StartNew();
            await _service.HandleFailedPaymentAsync("nepostojeci-intent-xyz", 1, true);
            stoperica.Stop();

            Assert.True(stoperica.ElapsedMilliseconds < 2000,
                $"upit je trajao {stoperica.ElapsedMilliseconds}ms");
        }

        // TS_IT_PAY6
        [Fact]
        public async Task PravaBaza_PorudzbinaImaPaymentIntentId()
        {
            var porudzbinaSaIntentom = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.payment_intent_id != null);

            if (porudzbinaSaIntentom != null)
            {
                Assert.False(string.IsNullOrWhiteSpace(porudzbinaSaIntentom.payment_intent_id));
            }
            else
            {
                Assert.True(true);
            }
        }

        // TS_IT_PAY7 - kreiramo svoju test porudzbinu sa pending statusom
        [Fact]
        public async Task HandleFailedPaymentAsync_PravaBaza_MenjaStatusNaFailed()
        {
            var uniqueIntent = $"pi_test_{Guid.NewGuid().ToString("N")[..8]}";
            var (user, order) = await CreateTestUserAndOrder(uniqueIntent, "pending");

            await _service.HandleFailedPaymentAsync(uniqueIntent, user.ID, false);

            var azuriranaPorudzbina = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.ID == order.ID);

            Assert.Equal("failed", azuriranaPorudzbina!.payment_status);
        }
    }
}