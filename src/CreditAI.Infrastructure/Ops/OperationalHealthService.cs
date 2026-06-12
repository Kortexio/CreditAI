using System.Diagnostics;
using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Ops;

public sealed class OperationalHealthService : IOperationalHealthService
{
    private readonly ICrcGateway _crcGateway;
    private readonly ICirbeGateway _cirbeGateway;
    private readonly IEnumerable<IDataProvider> _dataProviders;

    public OperationalHealthService(
        ICrcGateway crcGateway,
        ICirbeGateway cirbeGateway,
        IEnumerable<IDataProvider> dataProviders)
    {
        _crcGateway = crcGateway;
        _cirbeGateway = cirbeGateway;
        _dataProviders = dataProviders;
    }

    public async Task<OperationalHealthReportDto> GetReportAsync(CancellationToken ct)
    {
        var crc = await _crcGateway.CheckHealthAsync(ct);
        var cirbe = await _cirbeGateway.CheckHealthAsync(ct);
        var providers = new List<ProviderHealthDto> { crc, cirbe };

        foreach (var provider in _dataProviders)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                var health = await provider.CheckHealthAsync(ct);
                sw.Stop();
                providers.Add(health with { LatencyMs = (int)sw.ElapsedMilliseconds });
            }
            catch (Exception ex)
            {
                sw.Stop();
                providers.Add(new ProviderHealthDto(
                    provider.ProviderName,
                    provider.IsRegulatorySource,
                    Healthy: false,
                    (int)sw.ElapsedMilliseconds,
                    ex.Message));
            }
        }

        return new OperationalHealthReportDto(DateTimeOffset.UtcNow, crc.Healthy, providers);
    }
}
