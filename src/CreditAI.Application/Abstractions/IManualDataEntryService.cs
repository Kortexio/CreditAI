using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public interface IManualDataEntryService
{
    Task<ManualDataEntryFormDto> GetFormAsync(Guid requestId, CancellationToken ct);

    Task<ManualDataSubmitResult> SubmitAsync(SubmitManualDataCommand command, CancellationToken ct);

    Task<IReadOnlyList<ManualDataPendingItemDto>> GetPendingAsync(int take, CancellationToken ct);

    Task RecordProviderFetchOutcomeAsync(
        Guid requestId,
        string sourceKey,
        bool apiSuccess,
        string? failureReason,
        IReadOnlyDictionary<string, double> metrics,
        CancellationToken ct);

    Task RecordCrcFailureAsync(Guid requestId, string reason, CancellationToken ct);

    Task RecordCirbeFailureAsync(Guid requestId, string reason, CancellationToken ct);

    Task RecordWorldCheckFailureAsync(Guid requestId, string providerReference, CancellationToken ct);

    Task<CrcConsultationResult?> TryGetManualCrcAsync(Guid requestId, CancellationToken ct);

    Task<CrcConsultationResult?> TryGetManualCirbeAsync(Guid requestId, CancellationToken ct);

    Task<AmlManualScreeningDto?> TryGetManualAmlAsync(Guid requestId, CancellationToken ct);

    Task<IReadOnlyDictionary<string, double>?> TryGetManualMetricsAsync(
        Guid requestId,
        string sourceKey,
        CancellationToken ct);

    Task<bool> HasUnresolvedGapsAsync(Guid requestId, ApplicantSegment segment, CancellationToken ct);

    Task MarkAwaitingManualDataAsync(Guid requestId, CancellationToken ct);

    Task<IReadOnlyList<string>> GetPendingSourceKeysAsync(Guid requestId, ApplicantSegment segment, CancellationToken ct);

    Task MarkIntakeInProgressAsync(Guid requestId, CancellationToken ct);
}

public sealed record ManualDataEntryFormDto(
    Guid RequestId,
    ApplicantSegment Segment,
    string RequestStatus,
    bool FormEnabled,
    IReadOnlyList<ManualDataSourceFormDto> Sources
);

public sealed record ManualDataSourceFormDto(
    string SourceKey,
    string DisplayName,
    string OutcomeReason,
    string? ApiFailureReason,
    bool FormEnabled,
    bool Submitted,
    DateTimeOffset? SubmittedAt,
    string? EnteredBy,
    IReadOnlyList<ManualDataFieldDefinitionDto> Fields,
    IReadOnlyDictionary<string, string> CurrentValues
);

public sealed record ManualDataFieldDefinitionDto(
    string Key,
    string Label,
    string DataType,
    bool Required);

public sealed record SubmitManualDataCommand(
    Guid RequestId,
    string SourceKey,
    string EnteredBy,
    string Justification,
    IReadOnlyDictionary<string, string> Values
);

public sealed record ManualDataSubmitResult(
    Guid RequestId,
    string SourceKey,
    bool AllGapsResolved
);

public sealed record ManualDataPendingItemDto(
    Guid RequestId,
    ApplicantSegment Segment,
    decimal AmountRequested,
    IReadOnlyList<string> PendingSources,
    DateTimeOffset CreatedAt
);

public sealed record AmlManualScreeningDto(
    bool SanctionsHit,
    bool PepFlag,
    string ProviderReference
);

public sealed class ManualDataRequiredException : Exception
{
    public ManualDataRequiredException(Guid requestId, IReadOnlyList<string> pendingSources)
        : base("Dados manuais obrigatórios — integração indisponível, incompleta ou vazia.")
    {
        RequestId = requestId;
        PendingSources = pendingSources;
    }

    public Guid RequestId { get; }
    public IReadOnlyList<string> PendingSources { get; }
}
