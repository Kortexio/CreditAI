using CreditAI.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Monitoring;

public sealed class EarlyWarningBatchHostedService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly EarlyWarningBatchOptions _options;
    private readonly ILogger<EarlyWarningBatchHostedService> _logger;

    public EarlyWarningBatchHostedService(
        IServiceProvider services,
        IOptions<EarlyWarningBatchOptions> options,
        ILogger<EarlyWarningBatchHostedService> logger)
    {
        _services = services;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
            return;

        var delay = TimeSpan.FromMinutes(Math.Max(5, _options.IntervalMinutes));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                var runner = scope.ServiceProvider.GetRequiredService<IEarlyWarningBatchRunner>();
                await runner.RunBatchAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha na varredura batch EWI");
            }

            await Task.Delay(delay, stoppingToken);
        }
    }
}
