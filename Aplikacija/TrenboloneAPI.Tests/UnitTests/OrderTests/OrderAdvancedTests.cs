using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.OrderTests
{
    [Collection("Integration")]
    public class OrderAdvancedTests : IAsyncLifetime
    {
        private ProjContext _context = null!;
        private readonly List<int> _insertedUserIds = new();
        private readonly List<int> _insertedProductIds = new();
        private readonly List<int> _insertedMembershipIds = new();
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

            if (_insertedProductIds.Any())
            {
                var products = await _context.Products
                    .IgnoreQueryFilters()
                    .Where(p => _insertedProductIds.Contains(p.ID))
                    .ToListAsync();
                _context.Products.RemoveRange(products);
                await _context.SaveChangesAsync();
            }

            if (_insertedMembershipIds.Any())
            {
                var memberships = await _context.Memberships
                    .IgnoreQueryFilters()
                    .Where(m => _insertedMembershipIds.Contains(m.Id))
                    .ToListAsync();
                _context.Memberships.RemoveRange(memberships);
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

        private async Task<Products> CreateTestProduct(double price = 1500)
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var product = new Products
            {
                name = $"Proizvod{uniqueTag}",
                slug = $"proizvod-{uniqueTag}",
                description = "opis",
                price = price,
                stock_quantity = 10,
                image_url = "http://test.com/slika.jpg",
                is_active = true,
                is_deleted = false,
                is_new = true
            };
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
            _insertedProductIds.Add(product.ID);
            return product;
        }

        private async Task<Membership> CreateTestMembership(double price = 2000)
        {
            var uniqueTag = Guid.NewGuid().ToString("N")[..8];
            var membership = new Membership
            {
                Name = $"Clanarina{uniqueTag}",
                DurationDays = 30,
                Price = price,
                Description = "opis",
                IsActive = true,
                IsDeleted = false
            };
            _context.Memberships.Add(membership);
            await _context.SaveChangesAsync();
            _insertedMembershipIds.Add(membership.Id);
            return membership;
        }

        private async Task<OrderResponseDto> CreateAndTrack(OrderService service, CreateOrderDto dto)
        {
            var result = await service.CreateAsync(dto);
            if (result != null) _insertedOrderIds.Add(result.Id);
            return result!;
        }

        // scenario: kreiraj porudzbinu, proveri status, promeni status, proveri novu vrednost
        [Fact]
        public async Task KreirajPorudzbinu_ProveriStatus_PromeniStatus()
        {
            var user = await CreateTestUser();
            var product = await CreateTestProduct(1500);

            var service = new OrderService(_context);

            var kreirana = await CreateAndTrack(service, new CreateOrderDto
            {
                UserId = user.ID,
                DeliveryType = Delivery_Type.Gym_Pickup,
                PaymentMethod = "card",
                OrderItems = new List<CreateOrderItemDto>
                {
                    new CreateOrderItemDto { ProductId = product.ID, Quantity = 1 }
                }
            });

            Assert.NotNull(kreirana);
            Assert.Equal("Pending", kreirana.OrderStatus);

            var azurirana = await service.UpdateStatusAsync(kreirana.Id, Order_Status.Confirmed);
            Assert.Equal("Confirmed", azurirana!.OrderStatus);

            var isporucena = await service.UpdateStatusAsync(kreirana.Id, Order_Status.Delivered);
            Assert.Equal("Delivered", isporucena!.OrderStatus);
        }

        // scenario: kreiraj porudzbinu sa vise stavki, proveri ukupnu cenu
        [Fact]
        public async Task KreirajPorudzbinuSaViseStavki_ProveriUkupnuCenu()
        {
            var user = await CreateTestUser();
            var product1 = await CreateTestProduct(1000);
            var product2 = await CreateTestProduct(2000);

            var service = new OrderService(_context);

            var kreirana = await CreateAndTrack(service, new CreateOrderDto
            {
                UserId = user.ID,
                DeliveryType = Delivery_Type.Gym_Pickup,
                PaymentMethod = "card",
                OrderItems = new List<CreateOrderItemDto>
                {
                    new CreateOrderItemDto { ProductId = product1.ID, Quantity = 2 },
                    new CreateOrderItemDto { ProductId = product2.ID, Quantity = 1 }
                }
            });

            Assert.Equal(4000, kreirana.TotalPrice);
            Assert.Equal(2, kreirana.OrderItems.Count);
        }

        // scenario: kreiraj vise porudzbina za istog korisnika, dohvati sve
        [Fact]
        public async Task VisPorudzbina_ZaIstogKorisnika_DohvatiSve()
        {
            var user = await CreateTestUser();
            var product = await CreateTestProduct(1500);

            var service = new OrderService(_context);

            for (int i = 0; i < 3; i++)
            {
                await CreateAndTrack(service, new CreateOrderDto
                {
                    UserId = user.ID,
                    DeliveryType = Delivery_Type.Gym_Pickup,
                    PaymentMethod = "card",
                    OrderItems = new List<CreateOrderItemDto>
                    {
                        new CreateOrderItemDto { ProductId = product.ID, Quantity = 1 }
                    }
                });
            }

            var porudzbine = await service.GetByUserIdAsync(user.ID);
            Assert.Equal(3, porudzbine.Count());
        }

        // scenario: kreiraj porudzbinu sa clanarinome, proveri ukupnu cenu
        [Fact]
        public async Task KreirajPorudzbinuSaClanarinom_ProveriUkupnuCenu()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership(2000);

            var service = new OrderService(_context);

            var kreirana = await CreateAndTrack(service, new CreateOrderDto
            {
                UserId = user.ID,
                DeliveryType = Delivery_Type.Gym_Pickup,
                PaymentMethod = "card",
                OrderItems = new List<CreateOrderItemDto>
                {
                    new CreateOrderItemDto { MembershipId = membership.Id, Quantity = 1 }
                }
            });

            Assert.NotNull(kreirana);
            Assert.Equal(2000, kreirana.TotalPrice);
        }

        // scenario: porudzbina bez stavki baca gresku
        [Fact]
        public async Task PorudzbinaBezStavki_BacaGresku()
        {
            var user = await CreateTestUser();
            var service = new OrderService(_context);

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.CreateAsync(new CreateOrderDto
                {
                    UserId = user.ID,
                    DeliveryType = Delivery_Type.Gym_Pickup,
                    PaymentMethod = "card",
                    OrderItems = new List<CreateOrderItemDto>
                    {
                        new CreateOrderItemDto { Quantity = 1 }
                    }
                }));
        }

        // scenario: dohvati porudzbinu po id-u, proveri sve podatke
        [Fact]
        public async Task DohvatiPorudzbinuPoId_ProveriSvePodatke()
        {
            var user = await CreateTestUser();
            var product = await CreateTestProduct(3000);

            var service = new OrderService(_context);

            var kreirana = await CreateAndTrack(service, new CreateOrderDto
            {
                UserId = user.ID,
                DeliveryType = Delivery_Type.Gym_Pickup,
                PaymentMethod = "card",
                OrderItems = new List<CreateOrderItemDto>
                {
                    new CreateOrderItemDto { ProductId = product.ID, Quantity = 2 }
                }
            });

            var dohvacena = await service.GetByIdAsync(kreirana.Id);

            Assert.NotNull(dohvacena);
            Assert.Equal(kreirana.OrderNumber, dohvacena.OrderNumber);
            Assert.Equal(6000, dohvacena.TotalPrice);
            Assert.Equal("Pending", dohvacena.OrderStatus);
            Assert.Equal(user.ID, dohvacena.UserId);
        }
    }
}