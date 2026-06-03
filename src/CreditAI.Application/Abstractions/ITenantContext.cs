namespace CreditAI.Application.Abstractions;

/// <summary>
/// Contexto de tenant/unidade (blueprint §15 — RLS por tenant_id).
/// </summary>
public interface ITenantContext
{
    Guid? TenantId { get; }

    bool IsFilterEnabled { get; }
}
