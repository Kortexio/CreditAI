using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Providers;

/// <summary>
/// Stateless CRC adapter stub. No in-memory or distributed cache is used.
/// </summary>
public sealed class StubCrcGateway : ICrcGateway
{
    private readonly CreditAiDbContext _dbContext;

    public StubCrcGateway(CreditAiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CrcConsultationResult> ConsultAsync(Guid requestId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var purpose = await _dbContext.CreditRequests.AsNoTracking()
            .Where(x => x.Id == requestId)
            .Select(x => x.Purpose)
            .FirstOrDefaultAsync(ct);

        if (!string.IsNullOrEmpty(purpose)
            && purpose.Contains("CRC-UNAVAILABLE", StringComparison.OrdinalIgnoreCase))
        {
            throw new CrcConsultationUnavailableException(
                requestId,
                "CRC stub indisponivel (simulacao de falha BPnet).");
        }

        var contracts = Math.Abs(requestId.GetHashCode()) % 4;
        var hasIncidents = contracts >= 3;

        return new CrcConsultationResult(
            requestId,
            HasActiveIncidents: hasIncidents,
            ActiveContracts: contracts,
            ConsultedAt: DateTimeOffset.UtcNow,
            SourceSystem: "CRC-STUB");
    }

    public Task<CrcMonthlyReportResult> SubmitMonthlyReportAsync(CrcMonthlyReportCommand command, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (command.ReportYear < 2000 || command.ReportMonth is < 1 or > 12)
            throw new InvalidOperationException("Período de reporte CRC inválido.");

        var reference = $"CRC-RPT-{command.ReportYear:D4}{command.ReportMonth:D2}-{Guid.NewGuid():N}"[..32];
        return Task.FromResult(new CrcMonthlyReportResult(
            reference,
            DateTimeOffset.UtcNow,
            command.Entries.Count));
    }

    public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(new ProviderHealthDto(
            "CRC-STUB",
            IsRegulatorySource: true,
            Healthy: true,
            0,
            "BPnet stub disponivel"));
    }
}
