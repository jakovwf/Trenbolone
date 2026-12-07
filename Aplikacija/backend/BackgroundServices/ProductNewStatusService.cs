using TrenboloneAPI.Context;

namespace TrenboloneAPI.BackgroundServices
{
    public class ProductNewStatusService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ProductNewStatusService> _logger;

        public ProductNewStatusService(IServiceProvider serviceProvider, ILogger<ProductNewStatusService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ProjContext>();

                    var cutoff = DateTime.UtcNow.AddMonths(-1);

                    var updated = await db.Products
                        .Where(p => p.is_new && p.created_at < cutoff)
                        .ExecuteUpdateAsync(
                            s => s.SetProperty(p => p.is_new, false),
                            stoppingToken
                        );

                    _logger.LogInformation($"{updated} proizvoda updateovano na is_new = false");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Greška u ProductNewStatusService");
                }

                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
        }
    }
}