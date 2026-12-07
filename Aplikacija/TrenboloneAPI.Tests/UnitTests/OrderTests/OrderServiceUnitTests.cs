using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations;
using Xunit;

namespace TrenboloneAPI.Tests.UnitTests.OrderTests
{
    [Collection("Integration")]
    public class OrderServiceUnitTests : IAsyncLifetime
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

        // TS_O1
        [Fact]
        public async Task GetAllAsync_ImaPorudzbina_VracaListu()
        {
            var user = await CreateTestUser();
            var product = await CreateTestProduct();

            var order = new Orders
            {
                order_number = $"TEST-{Guid.NewGuid().ToString("N")[..8]}",
                user = user,
                ordered_items = new List<OrderItems>
                {
                    new OrderItems
                    {
                        product = product,
                        productID = product.ID,
                        quantity = 1,
                        unit_price = product.price,
                        total_price = product.price
                    }
                },
                order_status = Order_Status.Pending,
                delivery_type = Delivery_Type.Gym_Pickup,
                payment_method = "card",
                created_at = DateTime.UtcNow
            };
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            _insertedOrderIds.Add(order.ID);

            var service = new OrderService(_context);
            var result = await service.GetAllAsync();

            Assert.True(result.Count() >= 1);
        }

        // TS_O2
        [Fact]
        public async Task GetByIdAsync_PorudzbinаPostoji_VracaPorudzbinu()
        {
            var user = await CreateTestUser();
            var product = await CreateTestProduct();
            var orderNumber = $"TEST-{Guid.NewGuid().ToString("N")[..8]}";

            var order = new Orders
            {
                order_number = orderNumber,
                user = user,
                ordered_items = new List<OrderItems>
                {
                    new OrderItems
                    {
                        product = product,
                        productID = product.ID,
                        quantity = 1,
                        unit_price = product.price,
                        total_price = product.price
                    }
                },
                order_status = Order_Status.Pending,
                delivery_type = Delivery_Type.Gym_Pickup,
                payment_method = "card",
                created_at = DateTime.UtcNow
            };
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            _insertedOrderIds.Add(order.ID);

            var service = new OrderService(_context);
            var result = await service.GetByIdAsync(order.ID);

            Assert.NotNull(result);
            Assert.Equal(orderNumber, result.OrderNumber);
        }

        // TS_O3
        [Fact]
        public async Task GetByIdAsync_PorudzbinaNePostoji_VracaNull()
        {
            var service = new OrderService(_context);
            var result = await service.GetByIdAsync(-9999);
            Assert.Null(result);
        }

        // TS_O4
        [Fact]
        public async Task CreateAsync_ValidnaPorudzbinaProizvod_KreiraPorudzbinu()
        {
            var user = await CreateTestUser();
            var product = await CreateTestProduct(1500);

            var service = new OrderService(_context);
            var dto = new CreateOrderDto
            {
                UserId = user.ID,
                DeliveryType = Delivery_Type.Gym_Pickup,
                PaymentMethod = "card",
                OrderItems = new List<CreateOrderItemDto>
                {
                    new CreateOrderItemDto { ProductId = product.ID, Quantity = 2 }
                }
            };

            var result = await service.CreateAsync(dto);
            if (result != null) _insertedOrderIds.Add(result.Id);

            Assert.NotNull(result);
            Assert.Equal(3000, result.TotalPrice);
        }

        // TS_O5
        [Fact]
        public async Task CreateAsync_ValidnaPorudzbinaClanarina_KreiraPorudzbinu()
        {
            var user = await CreateTestUser();
            var membership = await CreateTestMembership(2000);

            var service = new OrderService(_context);
            var dto = new CreateOrderDto
            {
                UserId = user.ID,
                DeliveryType = Delivery_Type.Gym_Pickup,
                PaymentMethod = "card",
                OrderItems = new List<CreateOrderItemDto>
                {
                    new CreateOrderItemDto { MembershipId = membership.Id, Quantity = 1 }
                }
            };

            var result = await service.CreateAsync(dto);
            if (result != null) _insertedOrderIds.Add(result.Id);

            Assert.NotNull(result);
            Assert.Equal(2000, result.TotalPrice);
        }

        // TS_O6
        [Fact]
        public async Task CreateAsync_NepostojeciKorisnik_BacaGresku()
        {
            var service = new OrderService(_context);
            var dto = new CreateOrderDto
            {
                UserId = -9999,
                DeliveryType = Delivery_Type.Gym_Pickup,
                PaymentMethod = "card",
                OrderItems = new List<CreateOrderItemDto>
                {
                    new CreateOrderItemDto { ProductId = 1, Quantity = 1 }
                }
            };

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateAsync(dto));
        }

        // TS_O7
        [Fact]
        public async Task CreateAsync_NepostojeciProizvod_BacaGresku()
        {
            var user = await CreateTestUser();

            var service = new OrderService(_context);
            var dto = new CreateOrderDto
            {
                UserId = user.ID,
                DeliveryType = Delivery_Type.Gym_Pickup,
                PaymentMethod = "card",
                OrderItems = new List<CreateOrderItemDto>
                {
                    new CreateOrderItemDto { ProductId = -9999, Quantity = 1 }
                }
            };

            await Assert.ThrowsAsync<KeyNotFoundException>(() => service.CreateAsync(dto));
        }

        // TS_O8
        [Fact]
        public async Task UpdateStatusAsync_PorudzbinaPostoji_MenjaStatus()
        {
            var user = await CreateTestUser();
            var product = await CreateTestProduct();

            var order = new Orders
            {
                order_number = $"TEST-{Guid.NewGuid().ToString("N")[..8]}",
                user = user,
                ordered_items = new List<OrderItems>
                {
                    new OrderItems
                    {
                        product = product,
                        productID = product.ID,
                        quantity = 1,
                        unit_price = product.price,
                        total_price = product.price
                    }
                },
                order_status = Order_Status.Pending,
                delivery_type = Delivery_Type.Gym_Pickup,
                payment_method = "card",
                created_at = DateTime.UtcNow
            };
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            _insertedOrderIds.Add(order.ID);

            var service = new OrderService(_context);
            var result = await service.UpdateStatusAsync(order.ID, Order_Status.Delivered);

            Assert.NotNull(result);
            Assert.Equal("Delivered", result.OrderStatus);
        }

        // TS_O9
        [Fact]
        public async Task UpdateStatusAsync_PorudzbinaNePostoji_VracaNull()
        {
            var service = new OrderService(_context);
            var result = await service.UpdateStatusAsync(-9999, Order_Status.Delivered);
            Assert.Null(result);
        }

        // TS_O10
        [Fact]
        public async Task GetByUserIdAsync_KorisnikImaPorudzbine_VracaPorudzbine()
        {
            var user1 = await CreateTestUser();
            var user2 = await CreateTestUser();
            var product = await CreateTestProduct();

            var order1 = new Orders
            {
                order_number = $"TEST-{Guid.NewGuid().ToString("N")[..8]}",
                user = user1,
                ordered_items = new List<OrderItems>
                {
                    new OrderItems
                    {
                        product = product,
                        productID = product.ID,
                        quantity = 1,
                        unit_price = product.price,
                        total_price = product.price
                    }
                },
                order_status = Order_Status.Pending,
                delivery_type = Delivery_Type.Gym_Pickup,
                payment_method = "card",
                created_at = DateTime.UtcNow
            };
            var order2 = new Orders
            {
                order_number = $"TEST-{Guid.NewGuid().ToString("N")[..8]}",
                user = user2,
                ordered_items = new List<OrderItems>
                {
                    new OrderItems
                    {
                        product = product,
                        productID = product.ID,
                        quantity = 1,
                        unit_price = product.price,
                        total_price = product.price
                    }
                },
                order_status = Order_Status.Pending,
                delivery_type = Delivery_Type.Gym_Pickup,
                payment_method = "card",
                created_at = DateTime.UtcNow
            };
            _context.Orders.AddRange(order1, order2);
            await _context.SaveChangesAsync();
            _insertedOrderIds.Add(order1.ID);
            _insertedOrderIds.Add(order2.ID);

            var service = new OrderService(_context);
            var result = await service.GetByUserIdAsync(user1.ID);

            Assert.Single(result);
        }

        // TS_O11
        [Fact]
        public async Task CreateAsync_StavkaBezProizvodaIBezClanarine_BacaGresku()
        {
            var user = await CreateTestUser();

            var service = new OrderService(_context);
            var dto = new CreateOrderDto
            {
                UserId = user.ID,
                DeliveryType = Delivery_Type.Gym_Pickup,
                PaymentMethod = "card",
                OrderItems = new List<CreateOrderItemDto>
                {
                    new CreateOrderItemDto { Quantity = 1 }
                }
            };

            await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(dto));
        }
    }
}