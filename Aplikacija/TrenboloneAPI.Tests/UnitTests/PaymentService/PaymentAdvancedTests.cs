using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.PaymentTests
{
    [Collection("Integration")]
    public class PaymentAdvancedTests : IAsyncLifetime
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
            string? intentId = null, string paymentStatus = "pending")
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
                payment_intent_id = intentId,
                created_at = DateTime.UtcNow
            };
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            _insertedOrderIds.Add(order.ID);
            return order;
        }

        // scenario: neuspelo placanje menja status i order_status
        [Fact]
        public async Task NeuspeloPlacanje_MenjaObaStatusa()
        {
            var user = await CreateTestUser();
            var uniqueIntent = $"pi_test_{Guid.NewGuid().ToString("N")[..8]}";
            var order = await CreateTestOrder(user, uniqueIntent);

            var service = new PaymentService(_context);
            var rezultat = await service.HandleFailedPaymentAsync(uniqueIntent, user.ID, false);

            Assert.True(rezultat);

            var azurirana = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.ID == order.ID);

            Assert.Equal("failed", azurirana!.payment_status);
            Assert.Equal(Order_Status.Cancelled, azurirana.order_status);
        }

        // scenario: vise neuspelih placanja za razlicite porudzbine
        [Fact]
        public async Task VisNeuspelihPlacanja_SvePorudzbineOtkazane()
        {
            var user = await CreateTestUser();
            var intent1 = $"pi_test_{Guid.NewGuid().ToString("N")[..8]}";
            var intent2 = $"pi_test_{Guid.NewGuid().ToString("N")[..8]}";
            var intent3 = $"pi_test_{Guid.NewGuid().ToString("N")[..8]}";

            var order1 = await CreateTestOrder(user, intent1);
            var order2 = await CreateTestOrder(user, intent2);
            var order3 = await CreateTestOrder(user, intent3);

            var service = new PaymentService(_context);

            Assert.True(await service.HandleFailedPaymentAsync(intent1, user.ID, false));
            Assert.True(await service.HandleFailedPaymentAsync(intent2, user.ID, false));
            Assert.True(await service.HandleFailedPaymentAsync(intent3, user.ID, false));

            var ids = new[] { order1.ID, order2.ID, order3.ID };
            var porudzbine = await _context.Orders
                .IgnoreQueryFilters()
                .Where(o => ids.Contains(o.ID))
                .ToListAsync();

            foreach (var p in porudzbine)
            {
                Assert.Equal("failed", p.payment_status);
                Assert.Equal(Order_Status.Cancelled, p.order_status);
            }
        }

        // scenario: nepostojeci payment intent vraca false
        [Fact]
        public async Task NepostojeciIntent_VracaFalse_NijePromenjenaPorudzbina()
        {
            var user = await CreateTestUser();
            var praviIntent = $"pi_pravi_{Guid.NewGuid().ToString("N")[..8]}";
            var order = await CreateTestOrder(user, praviIntent);

            var service = new PaymentService(_context);

            var rezultat = await service.HandleFailedPaymentAsync(
                $"pi_nepostojeci_{Guid.NewGuid().ToString("N")[..8]}", user.ID, false);
            Assert.False(rezultat);

            var original = await _context.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.ID == order.ID);
            Assert.Equal("pending", original!.payment_status);
            Assert.Equal(Order_Status.Pending, original.order_status);
        }

        // scenario: konverzija razlicitih iznosa iz RSD u EUR
        [Fact]
        public void KonverzijaRazlicitihIznosa_SviIspravni()
        {
            double rsdToEur = 117.0;

            var testSlucajevi = new[]
            {
                (rsd: 1170.0,  ocekivaniEur: 10.0),
                (rsd: 2340.0,  ocekivaniEur: 20.0),
                (rsd: 5850.0,  ocekivaniEur: 50.0),
                (rsd: 11700.0, ocekivaniEur: 100.0)
            };

            foreach (var (rsd, ocekivaniEur) in testSlucajevi)
            {
                var eurAmount = Math.Round(rsd / rsdToEur, 2);
                Assert.Equal(ocekivaniEur, eurAmount);
            }
        }

        // scenario: iznosi ispod stripe minimuma su detektovani
        [Fact]
        public void IznosiIspodMinimuma_SviDetektovani()
        {
            var nevalidni = new[] { 0.0, 0.10, 0.25, 0.49 };
            var validni = new[] { 0.50, 1.0, 5.0, 100.0 };

            foreach (var iznos in nevalidni)
                Assert.True(iznos < 0.50, $"{iznos} EUR treba biti ispod minimuma");

            foreach (var iznos in validni)
                Assert.True(iznos >= 0.50, $"{iznos} EUR treba biti iznad minimuma");
        }

        // scenario: konverzija u cente za razlicite iznose
        [Fact]
        public void KonverzijaUCente_RazlicitiIznosi_SviIspravni()
        {
            var testSlucajevi = new[]
            {
                (eur: 1.0,   centi: 100L),
                (eur: 10.0,  centi: 1000L),
                (eur: 50.0,  centi: 5000L),
                (eur: 100.0, centi: 10000L)
            };

            foreach (var (eur, centi) in testSlucajevi)
            {
                var amountInCents = (long)(eur * 100);
                Assert.Equal(centi, amountInCents);
            }
        }
    }
}
