using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Regulatory;

public sealed class UifGoAmlExportService : IUifGoAmlExportService
{
    private readonly CreditAiDbContext _db;

    public UifGoAmlExportService(CreditAiDbContext db) => _db = db;

    public async Task<UifGoAmlExportResult> ExportCaseAsync(Guid amlCaseId, CancellationToken ct)
    {
        var amlCase = await _db.AmlCases.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == amlCaseId, ct)
            ?? throw new InvalidOperationException("Caso AML nao encontrado.");

        if (!amlCase.UifReported || string.IsNullOrWhiteSpace(amlCase.UifReportRef))
            throw new InvalidOperationException("Caso AML ainda nao reportado a UIF.");

        var request = await _db.CreditRequests.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == amlCase.RequestId, ct);

        var doc = new XDocument(
            new XElement("goAML",
                new XElement("reportReference", amlCase.UifReportRef),
                new XElement("requestId", amlCase.RequestId),
                new XElement("riskRating", amlCase.RiskRating),
                new XElement("sanctionsHit", amlCase.SanctionsHit),
                new XElement("pepFlag", amlCase.PepFlag),
                new XElement("segment", request?.Segment ?? "UNKNOWN"),
                new XElement("exportedAt", DateTimeOffset.UtcNow.ToString("O")),
                new XElement("disclaimer", "STUB goAML — substituir por integracao portal UIF em producao.")));

        var bytes = Encoding.UTF8.GetBytes(doc.ToString());

        await AuditLogChainHelper.AppendAsync(
            _db,
            "GOAML_EXPORTED",
            "AmlCase",
            amlCase.RequestId,
            JsonSerializer.Serialize(new
            {
                amlCaseId,
                amlCase.UifReportRef,
                FileName = $"goaml-{amlCaseId:N}.xml"
            }),
            ct);
        await _db.SaveChangesAsync(ct);

        return new UifGoAmlExportResult(
            amlCaseId,
            $"goaml-{amlCaseId:N}.xml",
            "application/xml",
            bytes,
            amlCase.UifReportRef);
    }
}
