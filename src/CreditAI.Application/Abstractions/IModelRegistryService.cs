using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public interface IModelRegistryService
{
    Task<IReadOnlyList<ModelRegistryEntryDto>> GetEntriesAsync(ApplicantSegment? segment, CancellationToken ct);

    Task<ModelRegistryEntryDto> RegisterDraftAsync(RegisterModelDraftCommand command, CancellationToken ct);

    Task<ModelRegistryEntryDto> ApproveAsync(ApproveModelCommand command, CancellationToken ct);

    Task<ModelRegistryEntryDto?> GetCurrentApprovedAsync(ApplicantSegment segment, CancellationToken ct);
}

public sealed record ApproveModelCommand(
    Guid ModelId,
    string ApprovedBy,
    string ApprovalNotes
);
