using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace CreditAI.Infrastructure.Intake;

public sealed class CreditRequestIntakeService : ICreditRequestIntakeService
{
    private readonly CreditAiDbContext _dbContext;

    public CreditRequestIntakeService(CreditAiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CreditRequestDto> CreateAsync(CreateCreditRequestCommand command, CancellationToken ct)
    {
        var consents = command.Consents ?? new CreditRequestConsents(
            CreditAssessment: true,
            RegulatoryCompliance: true,
            OpenBanking: false);
        CreditRequestConsentSerializer.ValidateRequired(consents);

        var market = IberianMarketPolicy.ResolveMarket(command.ApplicantMarket, command.SubjectTaxId);
        var request = new CreditRequestEntity
        {
            Id = Guid.NewGuid(),
            TenantId = command.TenantId,
            ApplicantType = command.ApplicantType.ToString().ToUpperInvariant(),
            Segment = command.Segment.ToString().ToUpperInvariant(),
            AmountRequested = command.AmountRequested,
            TermMonths = command.TermMonths,
            Purpose = command.Purpose.Trim(),
            Status = CreditRequestStatus.Intake.ToString().ToUpperInvariant(),
            ApplicantMarket = ApplicantMarketCodes.ToCode(market),
            SubjectTaxId = string.IsNullOrWhiteSpace(command.SubjectTaxId)
                ? null
                : command.SubjectTaxId.Trim(),
            ConsentsJson = CreditRequestConsentSerializer.ToJson(consents),
            CreatedAt = DateTimeOffset.UtcNow,
            ConcurrencyVersion = 0
        };

        _dbContext.CreditRequests.Add(request);
        await AppendAuditLogAsync(request, consents, ct);
        await AppendConsentAuditLogAsync(request.Id, consents, ct);
        await _dbContext.SaveChangesAsync(ct);

        return ToDto(request);
    }

    public async Task<CreditRequestDto?> GetByIdAsync(Guid requestId, CancellationToken ct)
    {
        var entity = await _dbContext.CreditRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == requestId, ct);

        return entity is null ? null : ToDto(entity);
    }

    public async Task<IReadOnlyList<CreditRequestDto>> GetLatestAsync(int take, CancellationToken ct)
    {
        var limit = Math.Clamp(take, 1, 100);
        var entities = await _dbContext.CreditRequests
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);

        return entities.Select(ToDto).ToList();
    }

    public async Task<CreditRequestDto?> GetLatestBySubjectTaxIdAsync(string subjectTaxId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(subjectTaxId))
            return null;

        var normalized = subjectTaxId.Trim();
        var entity = await _dbContext.CreditRequests
            .AsNoTracking()
            .Where(x => x.SubjectTaxId == normalized)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(ct);

        return entity is null ? null : ToDto(entity);
    }

    private Task AppendConsentAuditLogAsync(Guid requestId, CreditRequestConsents consents, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            requestId,
            consents.CreditAssessment,
            consents.RegulatoryCompliance,
            consents.OpenBanking,
            recordedAt = DateTimeOffset.UtcNow
        });

        return AuditLogChainHelper.AppendAsync(
            _dbContext,
            "CONSENT_RECORDED",
            "CreditRequest",
            requestId,
            payload,
            ct);
    }

    private Task AppendAuditLogAsync(CreditRequestEntity request, CreditRequestConsents consents, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            request.Id,
            request.TenantId,
            request.ApplicantType,
            request.Segment,
            request.AmountRequested,
            request.TermMonths,
            request.Purpose,
            request.Status,
            request.CreatedAt,
            consents.CreditAssessment,
            consents.RegulatoryCompliance,
            consents.OpenBanking
        });

        return AuditLogChainHelper.AppendAsync(
            _dbContext,
            "CREDIT_REQUEST_INTAKE_CREATED",
            "CreditRequest",
            request.Id,
            payload,
            ct);
    }

    private static CreditRequestDto ToDto(CreditRequestEntity entity)
    {
        var applicantType = Enum.Parse<ApplicantType>(entity.ApplicantType, true);
        var segment = Enum.Parse<ApplicantSegment>(entity.Segment, true);
        var status = Enum.Parse<CreditRequestStatus>(entity.Status, true);
        return new CreditRequestDto(
            entity.Id,
            entity.TenantId,
            applicantType,
            segment,
            entity.AmountRequested,
            entity.TermMonths,
            entity.Purpose,
            status,
            entity.CreatedAt,
            CreditRequestConsentSerializer.FromJson(entity.ConsentsJson),
            ApplicantMarketCodes.FromCode(entity.ApplicantMarket),
            entity.SubjectTaxId);
    }
}
