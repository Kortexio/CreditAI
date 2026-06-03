namespace CreditAI.Application.Abstractions;

public interface IApplicantExplanationService
{
    Task<ApplicantExplanationDto?> GetByRequestIdAsync(Guid requestId, CancellationToken ct);
}
