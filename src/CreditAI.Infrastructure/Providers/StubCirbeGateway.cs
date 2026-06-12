using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Providers;

public sealed class StubCirbeGateway : ICirbeGateway
{
    public Task<CirbeConsultationResult> ConsultAsync(Guid requestId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var hash = Math.Abs(requestId.GetHashCode());
        var incidents = hash % 7 == 0;
        var contracts = hash % 5;

        return Task.FromResult(new CirbeConsultationResult(
            requestId,
            incidents,
            contracts,
            DateTimeOffset.UtcNow,
            "CIRBE-STUB"));
    }

    public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(new ProviderHealthDto("CIRBE-STUB", true, true, 10, "CIRBE BdE stub"));
    }
}
