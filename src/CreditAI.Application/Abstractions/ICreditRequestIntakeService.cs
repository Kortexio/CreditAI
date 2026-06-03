using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public interface ICreditRequestIntakeService
{
    Task<CreditRequestDto> CreateAsync(CreateCreditRequestCommand command, CancellationToken ct);
    Task<CreditRequestDto?> GetByIdAsync(Guid requestId, CancellationToken ct);
    Task<IReadOnlyList<CreditRequestDto>> GetLatestAsync(int take, CancellationToken ct);
}

public sealed record CreateCreditRequestCommand(
    Guid TenantId,
    ApplicantType ApplicantType,
    ApplicantSegment Segment,
    decimal AmountRequested,
    int TermMonths,
    string Purpose
);

public sealed record CreditRequestDto(
    Guid Id,
    Guid TenantId,
    ApplicantType ApplicantType,
    ApplicantSegment Segment,
    decimal AmountRequested,
    int TermMonths,
    string Purpose,
    CreditRequestStatus Status,
    DateTimeOffset CreatedAt
);
