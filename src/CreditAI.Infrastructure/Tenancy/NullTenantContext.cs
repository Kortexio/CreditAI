using CreditAI.Application.Abstractions;

namespace CreditAI.Infrastructure.Tenancy;

/// <summary>
/// Sem filtro de tenant (testes integração, jobs em background).
/// </summary>
public sealed class NullTenantContext : ITenantContext
{
    public static readonly NullTenantContext Instance = new();

    public Guid? TenantId => null;

    public bool IsFilterEnabled => false;
}
