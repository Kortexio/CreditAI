namespace CreditAI.Application.Abstractions;

/// <summary>
/// Tenant/unit context (multi-tenant RLS by tenant_id).
/// </summary>
public interface ITenantContext
{
    Guid? TenantId { get; }

    bool IsFilterEnabled { get; }
}
