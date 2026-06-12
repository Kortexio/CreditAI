using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public interface ICreditRequestIntakeService
{
    Task<CreditRequestDto> CreateAsync(CreateCreditRequestCommand command, CancellationToken ct);
    Task<CreditRequestDto?> GetByIdAsync(Guid requestId, CancellationToken ct);
    Task<IReadOnlyList<CreditRequestDto>> GetLatestAsync(int take, CancellationToken ct);
    Task<CreditRequestDto?> GetLatestBySubjectTaxIdAsync(string subjectTaxId, CancellationToken ct);
}

public sealed record CreditRequestConsents(
    bool CreditAssessment,
    bool RegulatoryCompliance,
    bool OpenBanking = false);

public sealed record CreateCreditRequestCommand(
    Guid TenantId,
    ApplicantType ApplicantType,
    ApplicantSegment Segment,
    decimal AmountRequested,
    int TermMonths,
    string Purpose,
    CreditRequestConsents? Consents = null,
    string? SubjectTaxId = null,
    ApplicantMarket? ApplicantMarket = null);

public sealed record CreditRequestDto(
    Guid Id,
    Guid TenantId,
    ApplicantType ApplicantType,
    ApplicantSegment Segment,
    decimal AmountRequested,
    int TermMonths,
    string Purpose,
    CreditRequestStatus Status,
    DateTimeOffset CreatedAt,
    CreditRequestConsents Consents,
    ApplicantMarket ApplicantMarket,
    string? SubjectTaxId
);
