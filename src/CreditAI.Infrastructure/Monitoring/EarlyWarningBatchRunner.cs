using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Monitoring;

public sealed class EarlyWarningBatchRunner : IEarlyWarningBatchRunner
{
    private readonly CreditAiDbContext _dbContext;
    private readonly IEarlyWarningMonitorService _monitor;
    private readonly EarlyWarningBatchOptions _options;
    private readonly ILogger<EarlyWarningBatchRunner> _logger;

    public EarlyWarningBatchRunner(
        CreditAiDbContext dbContext,
        IEarlyWarningMonitorService monitor,
        IOptions<EarlyWarningBatchOptions> options,
        ILogger<EarlyWarningBatchRunner> logger)
    {
        _dbContext = dbContext;
        _monitor = monitor;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<int> RunBatchAsync(CancellationToken ct)
    {
        var decidedStatus = CreditRequestStatus.Decided.ToString().ToUpperInvariant();
        var cutoff = DateTimeOffset.UtcNow.AddDays(-_options.LookbackDays);

        var decidedIds = await _dbContext.CreditRequests.AsNoTracking()
            .Where(x => x.Status == decidedStatus && x.CreatedAt >= cutoff)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => x.Id)
            .Take(_options.BatchSize * 4)
            .ToListAsync(ct);

        var recentSignalIds = await _dbContext.EarlyWarningSignals.AsNoTracking()
            .Where(x => decidedIds.Contains(x.RequestId) && x.CreatedAt >= DateTimeOffset.UtcNow.AddDays(-1))
            .Select(x => x.RequestId)
            .Distinct()
            .ToListAsync(ct);

        var pending = decidedIds.Except(recentSignalIds).Take(_options.BatchSize).ToList();
        var processed = 0;

        foreach (var requestId in pending)
        {
            try
            {
                await _monitor.EvaluatePostConcessionAsync(requestId, ct);
                processed++;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogDebug(ex, "EWI ignorado para {RequestId}", requestId);
            }
        }

        if (processed > 0)
            _logger.LogInformation("Batch EWI concluido: {Count} pedidos avaliados", processed);

        return processed;
    }
}
