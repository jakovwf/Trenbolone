using Microsoft.EntityFrameworkCore;
using TrenboloneAPI.Context;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Services.Implementations
{
    public class AdminStatsService : IAdminStatsService
    {
        private readonly ProjContext _context;

        public AdminStatsService(ProjContext context)
        {
            _context = context;
        }

        public async Task<int> GetCurrentUsersAsync()
        {
            return await _context.GymAccessLogs
                .Where(x => x.access_granted && x.exited_at == null)
                .Select(x => x.user.ID)
                .Distinct()
                .CountAsync();
        }

        public async Task<List<AdminStatsPointDto>> GetVisitStatsAsync(string period)
        {
            var now = DateTime.UtcNow;

            if (period == "day")
            {
                var start = now.Date;
                var end = start.AddDays(1);

                var logs = await _context.GymAccessLogs
                    .Include(x => x.user)
                    .Where(x => x.access_granted && x.scanned_at >= start && x.scanned_at < end)
                    .ToListAsync();

                return Enumerable.Range(0, 24)
                    .Select(hour => new AdminStatsPointDto
                    {
                        Label = $"{hour:00}h",
                        Value = logs.Count(x => x.scanned_at.Hour == hour)
                    })
                    .ToList();
            }

            var range = GetDateRange(period, now);
            var visits = await _context.GymAccessLogs
                .Include(x => x.user)
                .Where(x => x.access_granted && x.scanned_at >= range.Start && x.scanned_at < range.End)
                .ToListAsync();

            return BuildDateBuckets(period, range.Start, range.End)
                .Select(bucket => new AdminStatsPointDto
                {
                    Label = bucket.Label,
                    Value = visits
                        .Where(x => x.scanned_at >= bucket.Start && x.scanned_at < bucket.End)
                        .Select(x => x.user.ID)
                        .Distinct()
                        .Count()
                })
                .ToList();
        }

        public async Task<List<AdminStatsPointDto>> GetRevenueStatsAsync(string period)
        {
            var now = DateTime.UtcNow;
            var range = period == "day"
                ? (Start: now.Date, End: now.Date.AddDays(1))
                : GetDateRange(period, now);

            var orders = await _context.Orders
                .Include(o => o.ordered_items)
                .Where(o =>
                    o.created_at >= range.Start &&
                    o.created_at < range.End &&
                    (
                        o.payment_status == "succeeded" ||
                        o.order_status == Order_Status.Confirmed ||
                        o.order_status == Order_Status.Delivered
                    ))
                .ToListAsync();

            if (period == "day")
            {
                return Enumerable.Range(0, 24)
                    .Select(hour => new AdminStatsPointDto
                    {
                        Label = $"{hour:00}h",
                        Value = orders
                            .Where(o => o.created_at.Hour == hour)
                            .Sum(o => o.ordered_items.Sum(i => i.total_price))
                    })
                    .ToList();
            }

            return BuildDateBuckets(period, range.Start, range.End)
                .Select(bucket => new AdminStatsPointDto
                {
                    Label = bucket.Label,
                    Value = orders
                        .Where(o => o.created_at >= bucket.Start && o.created_at < bucket.End)
                        .Sum(o => o.ordered_items.Sum(i => i.total_price))
                })
                .ToList();
        }

        public async Task<AdminBusinessStatsDto> GetBusinessOverviewAsync(string period, int limit)
        {
            var now = DateTime.UtcNow;
            var safeLimit = Math.Clamp(limit, 1, 20);
            var range = period == "day"
                ? (Start: now.Date, End: now.Date.AddDays(1))
                : GetDateRange(period, now);

            var orderItems = await _context.OrderItems
                .Include(i => i.product)
                .Include(i => i.membership)
                .Include(i => i.order_id)
                .Where(i =>
                    i.order_id != null &&
                    i.order_id.created_at >= range.Start &&
                    i.order_id.created_at < range.End &&
                    (
                        i.order_id.payment_status == "succeeded" ||
                        i.order_id.order_status == Order_Status.Confirmed ||
                        i.order_id.order_status == Order_Status.Delivered
                    ))
                .ToListAsync();

            var topProducts = orderItems
                .Where(i => i.productID.HasValue && i.product != null)
                .GroupBy(i => new { Id = i.productID!.Value, i.product!.name })
                .Select(g => new AdminTopProductDto
                {
                    ProductId = g.Key.Id,
                    Name = g.Key.name,
                    QuantitySold = g.Sum(i => i.quantity),
                    Revenue = g.Sum(i => i.total_price)
                })
                .OrderByDescending(x => x.QuantitySold)
                .ThenByDescending(x => x.Revenue)
                .Take(safeLimit)
                .ToList();

            var topMemberships = orderItems
                .Where(i => i.membershipID.HasValue && i.membership != null)
                .GroupBy(i => new { Id = i.membershipID!.Value, i.membership!.Name })
                .Select(g => new AdminTopMembershipDto
                {
                    MembershipId = g.Key.Id,
                    Name = g.Key.Name,
                    QuantitySold = g.Sum(i => i.quantity),
                    Revenue = g.Sum(i => i.total_price)
                })
                .OrderByDescending(x => x.QuantitySold)
                .ThenByDescending(x => x.Revenue)
                .Take(safeLimit)
                .ToList();

            var productRevenue = orderItems
                .Where(i => i.productID.HasValue)
                .Sum(i => i.total_price);
            var membershipRevenue = orderItems
                .Where(i => i.membershipID.HasValue)
                .Sum(i => i.total_price);
            var totalRevenue = productRevenue + membershipRevenue;

            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var nextMonthStart = monthStart.AddMonths(1);

            var renewedThisMonth = await _context.UserMemberships
                .Where(um => um.start_date >= monthStart && um.start_date < nextMonthStart)
                .Select(um => um.user_id)
                .Distinct()
                .CountAsync();

            var notRenewedThisMonth = await _context.UserMemberships
                .Where(um =>
                    um.end_date >= monthStart &&
                    um.end_date < nextMonthStart &&
                    !_context.UserMemberships.Any(next =>
                        next.user_id == um.user_id &&
                        next.start_date > um.end_date))
                .Select(um => um.user_id)
                .Distinct()
                .CountAsync();

            var activeMemberships = await _context.UserMemberships
                .Include(um => um.membership)
                .Where(um =>
                    um.membership_id.HasValue &&
                    um.membership != null &&
                    um.start_date <= now &&
                    um.end_date >= now)
                .ToListAsync();

            var activeMembershipTotal = activeMemberships
                .Select(um => um.user_id)
                .Distinct()
                .Count();

            var distribution = activeMemberships
                .GroupBy(um => new { Id = um.membership_id!.Value, Name = um.membership!.Name })
                .Select(g =>
                {
                    var activeUsers = g.Select(um => um.user_id).Distinct().Count();
                    return new AdminMembershipDistributionDto
                    {
                        MembershipId = g.Key.Id,
                        Name = g.Key.Name,
                        ActiveUsers = activeUsers,
                        Percent = activeMembershipTotal == 0
                            ? 0
                            : Math.Round(activeUsers * 100.0 / activeMembershipTotal, 2)
                    };
                })
                .OrderByDescending(x => x.ActiveUsers)
                .ToList();

            return new AdminBusinessStatsDto
            {
                TopProducts = topProducts,
                TopMemberships = topMemberships,
                RevenueBreakdown = new AdminRevenueBreakdownDto
                {
                    ProductRevenue = productRevenue,
                    MembershipRevenue = membershipRevenue,
                    ProductRevenuePercent = totalRevenue == 0 ? 0 : Math.Round(productRevenue * 100.0 / totalRevenue, 2),
                    MembershipRevenuePercent = totalRevenue == 0 ? 0 : Math.Round(membershipRevenue * 100.0 / totalRevenue, 2)
                },
                MembershipRenewals = new AdminMembershipRenewalsDto
                {
                    RenewedThisMonth = renewedThisMonth,
                    NotRenewedThisMonth = notRenewedThisMonth
                },
                MembershipDistribution = distribution
            };
        }

        private static (DateTime Start, DateTime End) GetDateRange(string period, DateTime now)
        {
            var today = now.Date;

            return period switch
            {
                "week" => (today.AddDays(-6), today.AddDays(1)),
                "month" => (new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc), today.AddDays(1)),
                "sixMonths" => (new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-5), today.AddDays(1)),
                "year" => (new DateTime(today.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc), today.AddDays(1)),
                _ => (today.AddDays(-6), today.AddDays(1))
            };
        }

        private static List<(string Label, DateTime Start, DateTime End)> BuildDateBuckets(
            string period,
            DateTime start,
            DateTime end)
        {
            var dayNames = new[] { "Ned", "Pon", "Uto", "Sre", "Cet", "Pet", "Sub" };
            var monthNames = new[] { "Jan", "Feb", "Mar", "Apr", "Maj", "Jun", "Jul", "Avg", "Sep", "Okt", "Nov", "Dec" };

            if (period == "sixMonths" || period == "year")
            {
                var buckets = new List<(string Label, DateTime Start, DateTime End)>();
                var cursor = new DateTime(start.Year, start.Month, 1, 0, 0, 0, DateTimeKind.Utc);

                while (cursor < end)
                {
                    buckets.Add(($"{monthNames[cursor.Month - 1]} {cursor.Year}", cursor, cursor.AddMonths(1)));
                    cursor = cursor.AddMonths(1);
                }

                return buckets;
            }

            return Enumerable.Range(0, (end.Date - start.Date).Days)
                .Select(i =>
                {
                    var date = start.Date.AddDays(i);
                    var label = period == "week"
                        ? dayNames[(int)date.DayOfWeek]
                        : date.ToString("dd.MM");

                    return (label, date, date.AddDays(1));
                })
                .ToList();
        }
    }
}
