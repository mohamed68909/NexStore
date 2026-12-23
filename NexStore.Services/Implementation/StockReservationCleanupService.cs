using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NexStore.Services.Interfaces;

namespace NexStore.Services.Implementation
{
    public sealed class StockReservationCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<StockReservationCleanupService> _logger;

        public StockReservationCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<StockReservationCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                    using var scope = _scopeFactory.CreateScope();
                    var cartService = scope.ServiceProvider.GetRequiredService<ICartService>();
                    var released = await cartService.ReleaseExpiredStockReservationsAsync();
                    if (released > 0)
                        _logger.LogInformation("Processed {ReservationCount} expired stock reservations.", released);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Stock reservation cleanup failed.");
                }
            }
        }
    }
}
