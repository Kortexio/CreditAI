using System.Text.Json;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;

namespace CreditAI.Infrastructure.Pipeline;

internal static class PipelineStepAuditor
{
    public static async Task LogStepAsync(
        CreditAiDbContext db,
        string step,
        Guid requestId,
        object payload,
        CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(payload);
        await AuditLogChainHelper.AppendAsync(
            db,
            $"PIPELINE_{step}",
            "CreditRequest",
            requestId,
            json,
            ct);
    }
}
