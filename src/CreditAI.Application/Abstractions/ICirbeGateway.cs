namespace CreditAI.Application.Abstractions;

/// <summary>
/// Consulta CIRBE (BdE) — obrigatória para mercado espanhol. Sem cache (regime regulatório).
/// </summary>
public interface ICirbeGateway
{
    Task<CirbeConsultationResult> ConsultAsync(Guid requestId, CancellationToken ct);

    Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct);
}

public sealed record CirbeConsultationResult(
    Guid RequestId,
    bool HasActiveIncidents,
    int ActiveContracts,
    DateTimeOffset ConsultedAt,
    string SourceSystem
);

public sealed class CirbeConsultationUnavailableException : Exception
{
    public CirbeConsultationUnavailableException(Guid requestId, string message, Exception? inner = null)
        : base(message, inner)
    {
        RequestId = requestId;
    }

    public Guid RequestId { get; }
}
