using System.Diagnostics;
using CreditAI.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace CreditAI.Infrastructure.Providers;

/// <summary>
/// Decorator de telemetria operacional (latencia e falhas de providers — blueprint §16).
/// </summary>
public sealed class InstrumentedDataProvider : IDataProvider
{
    private readonly IDataProvider _inner;
    private readonly ILogger<InstrumentedDataProvider> _logger;

    public InstrumentedDataProvider(IDataProvider inner, ILogger<InstrumentedDataProvider> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public string ProviderName => _inner.ProviderName;

    public bool IsRegulatorySource => _inner.IsRegulatorySource;

    public IReadOnlyList<string> SupportedSegments => _inner.SupportedSegments;

    public async Task<ProviderFetchResult> FetchAsync(DataProviderFetchCommand command, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var result = await _inner.FetchAsync(command, ct);
            sw.Stop();
            _logger.LogInformation(
                "Provider {Provider} fetch requestId={RequestId} success={Success} durationMs={DurationMs}",
                ProviderName,
                command.RequestId,
                result.Success,
                sw.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(
                ex,
                "Provider {Provider} fetch failed requestId={RequestId} durationMs={DurationMs}",
                ProviderName,
                command.RequestId,
                sw.ElapsedMilliseconds);
            throw;
        }
    }

    public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct) => _inner.CheckHealthAsync(ct);
}
