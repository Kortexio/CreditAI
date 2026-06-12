namespace CreditAI.Application.Abstractions;

/// <summary>
/// Agentes de recolha/normalização (blueprint §7). Não calculam score nem decisão.
/// </summary>
public interface ICollectionAgent
{
    string AgentName { get; }

    IReadOnlyList<string> SupportedSegments { get; }

    Task<AgentData> CollectAsync(CollectionContext context, CancellationToken ct);
}

public sealed record CollectionContext(
    Guid RequestId,
    string Segment,
    string ApplicantType,
    decimal AmountRequested,
    int TermMonths,
    string Purpose,
    CrcConsultationResult? RegulatoryCreditResult,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> ProviderMetricsBySource);

public sealed record AgentData(
    string AgentName,
    IReadOnlyDictionary<string, double> NormalizedFields,
    double DataQuality,
    IReadOnlyList<string> SourcesUsed,
    IReadOnlyList<string> Flags);

public interface ICollectionAgentOrchestrator
{
    Task<AgentCollectionResult> CollectAllAsync(CollectionContext context, CancellationToken ct);
}

public sealed record AgentCollectionResult(
    IReadOnlyList<AgentData> Agents,
    IReadOnlyDictionary<string, double> MergedFields,
    double AggregateDataQuality);
