using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using NexStore.DataAccess.Data;
using NexStore.Entities.Repositories;
using NexStore.Services.Interfaces;
using NexStore.Utilities;

namespace NexStore.Services.Implementation
{
    // FIX 10: Replaced 4 individual synchronous DB queries with a single batched async call.
    // Results are cached for 60 seconds via IMemoryCache to reduce DB load on frequent page refreshes.
    public class DashboardService : IDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMemoryCache _cache;
        private readonly ApplicationDbContext? _context;

        // Cache key constant — single source of truth
        private const string StatsCacheKey = "dashboard_stats";

        public DashboardService(IUnitOfWork unitOfWork, IMemoryCache cache, ApplicationDbContext? context = null)
        {
            _unitOfWork = unitOfWork;
            _cache = cache;
            _context = context;
        }

        public async Task<DashboardStatsDto> GetStatsAsync()
        {
            // Attempt to retrieve from cache first
            if (_cache.TryGetValue(StatsCacheKey, out DashboardStatsDto? cached) && cached != null)
                return cached;

            // NOTE: DbContext is NOT thread-safe — queries must run sequentially.
            // Task.WhenAll would cause "A second operation was started on this context" exception.
            var totalOrders    = await _unitOfWork.OrderHeader.CountAsync();
            var approvedOrders = await _unitOfWork.OrderHeader.CountAsync(x => x.OrderStatus == SD.Approve);
            var totalUsers     = await _unitOfWork.ApplicationUser.CountAsync();
            var totalProducts  = await _unitOfWork.Product.CountAsync();

            var stats = new DashboardStatsDto(
                TotalOrders:    totalOrders,
                ApprovedOrders: approvedOrders,
                TotalUsers:     totalUsers,
                TotalProducts:  totalProducts
            );

            // Cache for 60 seconds with sliding expiry
            _cache.Set(StatsCacheKey, stats, new MemoryCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromSeconds(60)
            });

            return stats;
        }

        public async Task<SalesReportDto> GetSalesReportAsync(DateOnly startDate, DateOnly endDate)
        {
            if (_context == null)
                throw new InvalidOperationException("Sales reporting requires a database context.");
            if (endDate < startDate || endDate.DayNumber - startDate.DayNumber > 365)
                throw new ArgumentOutOfRangeException(nameof(endDate), "Choose a date range of up to 366 days.");

            var from = new DateTimeOffset(startDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var until = new DateTimeOffset(endDate.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var paidOrders = _context.OrderHeaders.AsNoTracking().Where(order =>
                order.PaymentStatus == SD.Approve && order.OrderDate >= from && order.OrderDate < until);

            var totals = await paidOrders
                .GroupBy(_ => 1)
                .Select(group => new { Count = group.Count(), Revenue = group.Sum(order => order.TotalPrice) })
                .SingleOrDefaultAsync();

            var dailyRows = await paidOrders
                .GroupBy(order => new { order.OrderDate.Year, order.OrderDate.Month, order.OrderDate.Day })
                .Select(group => new
                {
                    group.Key.Year,
                    group.Key.Month,
                    group.Key.Day,
                    Revenue = group.Sum(order => order.TotalPrice),
                    Count = group.Count()
                })
                .ToListAsync();
            var dailyByDate = dailyRows.ToDictionary(
                row => new DateOnly(row.Year, row.Month, row.Day),
                row => new DailySalesDto(new DateOnly(row.Year, row.Month, row.Day), row.Revenue, row.Count));
            var daily = Enumerable.Range(0, endDate.DayNumber - startDate.DayNumber + 1)
                .Select(offset =>
                {
                    var date = startDate.AddDays(offset);
                    return dailyByDate.TryGetValue(date, out var value)
                        ? value
                        : new DailySalesDto(date, 0m, 0);
                })
                .ToList();

            var topProducts = await _context.OrderDetails.AsNoTracking()
                .Where(detail => detail.OrderHeader.PaymentStatus == SD.Approve &&
                    detail.OrderHeader.OrderDate >= from && detail.OrderHeader.OrderDate < until)
                .GroupBy(detail => new { detail.ProductId, detail.Product.Name })
                .Select(group => new TopProductSalesDto(
                    group.Key.ProductId,
                    group.Key.Name,
                    group.Sum(detail => detail.Count),
                    group.Sum(detail => detail.Price * detail.Count)))
                .OrderByDescending(product => product.Revenue)
                .Take(10)
                .ToListAsync();

            var revenue = totals?.Revenue ?? 0m;
            var orderCount = totals?.Count ?? 0;
            return new SalesReportDto(
                startDate,
                endDate,
                revenue,
                orderCount,
                orderCount == 0 ? 0m : decimal.Round(revenue / orderCount, 2),
                daily,
                topProducts);
        }
    }
}
