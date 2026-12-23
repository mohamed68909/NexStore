namespace NexStore.Services.Interfaces
{
    // FIX 10: All methods are now async to avoid blocking thread pool threads on DB calls
    public interface IDashboardService
    {
        Task<DashboardStatsDto> GetStatsAsync();
        Task<SalesReportDto> GetSalesReportAsync(DateOnly startDate, DateOnly endDate);
    }

    public record SalesReportDto(
        DateOnly StartDate,
        DateOnly EndDate,
        decimal Revenue,
        int PaidOrders,
        decimal AverageOrderValue,
        IReadOnlyList<DailySalesDto> DailySales,
        IReadOnlyList<TopProductSalesDto> TopProducts);

    public record DailySalesDto(DateOnly Date, decimal Revenue, int Orders);
    public record TopProductSalesDto(int ProductId, string ProductName, int QuantitySold, decimal Revenue);

    /// <summary>DTO carrying all dashboard counters in a single DB query.</summary>
    public record DashboardStatsDto(
        int TotalOrders,
        int ApprovedOrders,
        int TotalUsers,
        int TotalProducts
    );
}
