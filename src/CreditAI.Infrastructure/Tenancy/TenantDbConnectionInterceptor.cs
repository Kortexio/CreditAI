using System.Data.Common;
using CreditAI.Application.Abstractions;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace CreditAI.Infrastructure.Tenancy;

/// <summary>
/// Define app.tenant_id na sessão PostgreSQL para RLS (blueprint §15).
/// </summary>
public sealed class TenantDbConnectionInterceptor : DbConnectionInterceptor
{
    private readonly ITenantContext _tenantContext;

    public TenantDbConnectionInterceptor(ITenantContext tenantContext)
    {
        _tenantContext = tenantContext;
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await SetTenantAsync(connection, cancellationToken);
        await base.ConnectionOpenedAsync(connection, eventData, cancellationToken);
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        SetTenant(connection);
        base.ConnectionOpened(connection, eventData);
    }

    private async Task SetTenantAsync(DbConnection connection, CancellationToken ct)
    {
        if (_tenantContext.TenantId is not { } tenantId || tenantId == Guid.Empty)
            return;

        await using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT set_config('app.tenant_id', @tid, false);";
        var param = cmd.CreateParameter();
        param.ParameterName = "tid";
        param.Value = tenantId.ToString();
        cmd.Parameters.Add(param);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private void SetTenant(DbConnection connection)
    {
        if (_tenantContext.TenantId is not { } tenantId || tenantId == Guid.Empty)
            return;

        using var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT set_config('app.tenant_id', @tid, false);";
        var param = cmd.CreateParameter();
        param.ParameterName = "tid";
        param.Value = tenantId.ToString();
        cmd.Parameters.Add(param);
        cmd.ExecuteNonQuery();
    }
}
