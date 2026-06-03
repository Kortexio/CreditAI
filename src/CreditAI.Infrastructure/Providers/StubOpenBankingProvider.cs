using System.Diagnostics;
using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Infrastructure.Providers;

/// <summary>
/// Stub PSD2/open banking (Yapily). Rendimento verificado com consentimento simulado; sem cache persistente.
/// </summary>
public sealed class StubOpenBankingProvider : IDataProvider
{
    public string ProviderName => "Yapily-STUB";

    public bool IsRegulatorySource => false;

    public IReadOnlyList<string> SupportedSegments { get; } =
        [nameof(ApplicantSegment.Consumer), nameof(ApplicantSegment.Sme)];

    public Task<ProviderFetchResult> FetchAsync(DataProviderFetchCommand command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (!SupportedSegments.Contains(command.Segment, StringComparer.OrdinalIgnoreCase))
        {
            return Task.FromResult(new ProviderFetchResult(
                command.RequestId,
                ProviderName,
                Success: false,
                Metrics: new Dictionary<string, double>(),
                FailureReason: "Segmento nao suportado pelo adaptador open banking.",
                DateTimeOffset.UtcNow));
        }

        if (command.Purpose?.Contains("PROVIDER-FAIL-Yapily", StringComparison.OrdinalIgnoreCase) == true)
        {
            return Task.FromResult(new ProviderFetchResult(
                command.RequestId,
                ProviderName,
                Success: false,
                Metrics: new Dictionary<string, double>(),
                FailureReason: "Open banking indisponivel (simulacao).",
                DateTimeOffset.UtcNow));
        }

        var seed = Math.Abs(command.RequestId.GetHashCode()) % 10;
        var monthlyNet = 2200 + seed * 180;
        var avgBalance = monthlyNet * 1.4;
        var incomeStabilityIndex = Math.Clamp(0.55 + seed * 0.04, 0.5, 0.95);

        IReadOnlyDictionary<string, double> metrics = new Dictionary<string, double>
        {
            ["monthly_net_income"] = monthlyNet,
            ["avg_balance_90d"] = avgBalance,
            ["income_stability_index"] = incomeStabilityIndex
        };

        return Task.FromResult(new ProviderFetchResult(
            command.RequestId,
            ProviderName,
            Success: true,
            metrics,
            FailureReason: null,
            DateTimeOffset.UtcNow));
    }

    public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var sw = Stopwatch.StartNew();
        sw.Stop();
        return Task.FromResult(new ProviderHealthDto(
            ProviderName,
            IsRegulatorySource: false,
            Healthy: true,
            (int)sw.ElapsedMilliseconds,
            "PSD2 stub disponivel"));
    }
}
