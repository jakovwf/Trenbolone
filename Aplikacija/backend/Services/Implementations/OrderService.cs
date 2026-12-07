using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class OrderService : IOrderService
    {
        private readonly ProjContext _context;

        public OrderService(ProjContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<OrderResponseDto>> GetAllAsync()
        {
            var orders = await _context.Orders
                .Include(o => o.user)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.product)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.membership)
                .OrderByDescending(o => o.created_at)
                .ToListAsync();

            return orders.Select(MapToResponseDto);
        }

        public async Task<OrderResponseDto?> GetByIdAsync(int id)
        {
            var order = await _context.Orders
                .Include(o => o.user)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.product)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.membership)
                .FirstOrDefaultAsync(o => o.ID == id);

            return order is null ? null : MapToResponseDto(order);
        }

        public async Task<IEnumerable<OrderResponseDto>> GetByUserIdAsync(int userId)
        {
            var orders = await _context.Orders
                .Include(o => o.user)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.product)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.membership)
                .Where(o => o.user.ID == userId)
                .OrderByDescending(o => o.created_at)
                .ToListAsync();

            return orders.Select(MapToResponseDto);
        }

        public async Task<OrderResponseDto> CreateAsync(CreateOrderDto dto)
        {
            var user = await _context.Users.FindAsync(dto.UserId);
            if (user is null)
                throw new KeyNotFoundException($"User with ID {dto.UserId} not found.");

            if (dto.OrderItems is null || dto.OrderItems.Count == 0)
                throw new ArgumentException("Order must contain at least one item.");

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var orderItems = new List<OrderItems>();
            var requestedProductQuantities = new Dictionary<int, int>();
            var requestedProductIds = new HashSet<int>();
            var requestedMembershipIds = new HashSet<int>();

            foreach (var item in dto.OrderItems)
            {
                if (item.Quantity < 1)
                    throw new ArgumentException("Quantity must be at least 1.");

                if (item.ProductId.HasValue == item.MembershipId.HasValue)
                    throw new ArgumentException("Each order item must have exactly one of ProductId or MembershipId.");

                double unitPrice = 0;
                Products? product     = null;
                Membership? membership = null;

                if (item.ProductId.HasValue)
                {
                    if (!requestedProductIds.Add(item.ProductId.Value))
                        throw new ArgumentException("Duplicate product items are not allowed.");

                    product = await _context.Products
                        .FirstOrDefaultAsync(p => p.ID == item.ProductId.Value && p.is_active && !p.is_deleted);
                    if (product is null)
                        throw new KeyNotFoundException($"Product with ID {item.ProductId} not found.");

                    if (!product.is_active)
                        throw new ArgumentException($"Proizvod {product.name} trenutno nije dostupan.");

                    if (item.Quantity <= 0)
                        throw new ArgumentException("Kolicina proizvoda mora biti veca od 0.");

                    requestedProductQuantities[item.ProductId.Value] =
                        requestedProductQuantities.GetValueOrDefault(item.ProductId.Value) + item.Quantity;

                    if (product.stock_quantity < requestedProductQuantities[item.ProductId.Value])
                        throw new ArgumentException($"Nema dovoljno na stanju za {product.name}. Dostupno: {product.stock_quantity}.");

                    unitPrice = product.price;
                }
                else if (item.MembershipId.HasValue)
                {
                    if (!requestedMembershipIds.Add(item.MembershipId.Value))
                        throw new ArgumentException("Duplicate membership items are not allowed.");

                    membership = await _context.Memberships
                        .FirstOrDefaultAsync(m => m.Id == item.MembershipId.Value && m.IsActive && !m.IsDeleted);
                    if (membership is null)
                        throw new KeyNotFoundException($"Membership with ID {item.MembershipId} not found.");

                    if (item.Quantity <= 0)
                        throw new ArgumentException("Kolicina mora biti veca od 0.");

                    unitPrice = membership.Price;
                }

                var totalPrice = unitPrice * item.Quantity; 

                orderItems.Add(new OrderItems
                {
                    product      = product,
                    membership   = membership,
                    productID    = item.ProductId,
                    membershipID = item.MembershipId,
                    quantity     = item.Quantity,
                    unit_price   = unitPrice,
                    total_price  = totalPrice  
                });
            }

            var order = new Orders
            {
                order_number   = Guid.NewGuid().ToString("N")[..10].ToUpper(),
                user           = user,
                ordered_items  = orderItems,
                order_status   = Order_Status.Pending,
                delivery_type  = dto.DeliveryType,
                payment_method = dto.PaymentMethod,
                created_at     = DateTime.UtcNow
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return MapToResponseDto(order);
        }

        public async Task<OrderResponseDto?> UpdateStatusAsync(int id, Order_Status status)
        {
            var order = await _context.Orders
                .Include(o => o.user)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.product)
                .Include(o => o.ordered_items)
                    .ThenInclude(oi => oi.membership)
                .FirstOrDefaultAsync(o => o.ID == id);

            if (order is null)
                return null;

            order.order_status = status;
            await _context.SaveChangesAsync();

            return MapToResponseDto(order);
        }

        private static OrderResponseDto MapToResponseDto(Orders order)
        {
            return new OrderResponseDto
            {
                Id            = order.ID,
                OrderNumber   = order.order_number,
                UserId        = order.user.ID,
                UserName      = order.user.username,
                OrderStatus   = order.order_status.ToString(),
                DeliveryType  = order.delivery_type.ToString(),
                PaymentMethod = order.payment_method,
                TotalPrice    = order.ordered_items.Sum(oi => oi.total_price),
                CreatedAt     = order.created_at,
                OrderItems    = order.ordered_items.Select(oi => new OrderItemResponseDto
                {
                    Id             = oi.ID,
                    ProductId      = oi.productID,
                    ProductName    = oi.product?.name,
                    MembershipId   = oi.membershipID,
                    MembershipName = oi.membership?.Name,
                    Quantity       = oi.quantity,
                    UnitPrice      = oi.unit_price,
                    TotalPrice     = oi.total_price
                }).ToList()
            };
        }
    }
}
