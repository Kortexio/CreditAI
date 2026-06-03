using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.ManualData;

public sealed class ManualDataEntryService : IManualDataEntryService
{
    private readonly CreditAiDbContext _db;

    public ManualDataEntryService(CreditAiDbContext db) => _db = db;

    public async Task<ManualDataEntryFormDto> GetFormAsync(Guid requestId, CancellationToken ct)
    {
        var request = await _db.CreditRequests.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == requestId, ct)
            ?? throw new InvalidOperationException("Pedido de credito nao encontrado.");

        var segment = Enum.Parse<ApplicantSegment>(request.Segment, true);
        var outcomes = await _db.ProviderIntegrationOutcomes.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct);
        var manual = await _db.ManualProviderData.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct);

        var sources = new List<ManualDataSourceFormDto>();
        foreach (var sourceKey in ManualDataEntryPolicy.ApplicableSources(segment))
        {
            var outcome = outcomes.FirstOrDefault(x => x.SourceKey == sourceKey);
            var submission = manual.FirstOrDefault(x => x.SourceKey == sourceKey);
            var outcomeReason = outcome?.OutcomeReason;
            var submitted = submission is not null;
            var formEnabled = ManualDataEntryPolicy.IsFormEnabled(outcomeReason, submitted);

            sources.Add(new ManualDataSourceFormDto(
                sourceKey,
                DisplayName(sourceKey),
                outcomeReason ?? "Ok",
                outcome?.FailureReason,
                formEnabled,
                submitted,
                submission?.EnteredAt,
                submission?.EnteredBy,
                ManualDataEntryPolicy.FieldDefinitions(sourceKey)
                    .Select(f => new ManualDataFieldDefinitionDto(f.Key, f.Label, f.DataType, f.Required))
                    .ToList(),
                submission is null
                    ? new Dictionary<string, string>()
                    : DeserializeValues(submission.ValuesJson)));
        }

        var anyEnabled = sources.Any(x => x.FormEnabled);
        return new ManualDataEntryFormDto(
            requestId,
            segment,
            request.Status,
            anyEnabled,
            sources);
    }

    public async Task<ManualDataSubmitResult> SubmitAsync(SubmitManualDataCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.Justification))
            throw new InvalidOperationException("Justificacao obrigatoria para dados manuais.");

        var request = await _db.CreditRequests
            .FirstOrDefaultAsync(x => x.Id == command.RequestId, ct)
            ?? throw new InvalidOperationException("Pedido de credito nao encontrado.");

        var segment = Enum.Parse<ApplicantSegment>(request.Segment, true);
        var outcome = await _db.ProviderIntegrationOutcomes.AsNoTracking()
            .FirstOrDefaultAsync(x => x.RequestId == command.RequestId && x.SourceKey == command.SourceKey, ct);

        if (outcome?.OutcomeReason is null)
            throw new InvalidOperationException("Entrada manual nao habilitada para esta fonte.");

        var existing = await _db.ManualProviderData
            .FirstOrDefaultAsync(x => x.RequestId == command.RequestId && x.SourceKey == command.SourceKey, ct);

        ValidateValues(command.SourceKey, command.Values);

        var valuesJson = JsonSerializer.Serialize(command.Values);
        if (existing is null)
        {
            _db.ManualProviderData.Add(new ManualProviderDataEntity
            {
                Id = Guid.NewGuid(),
                RequestId = command.RequestId,
                SourceKey = command.SourceKey,
                ValuesJson = valuesJson,
                EnteredBy = command.EnteredBy.Trim(),
                Justification = command.Justification.Trim(),
                EnteredAt = DateTimeOffset.UtcNow
            });
        }
        else
        {
            existing.ValuesJson = valuesJson;
            existing.EnteredBy = command.EnteredBy.Trim();
            existing.Justification = command.Justification.Trim();
            existing.EnteredAt = DateTimeOffset.UtcNow;
        }

        await AuditLogChainHelper.AppendAsync(
            _db,
            "MANUAL_PROVIDER_DATA_SUBMITTED",
            "CreditRequest",
            command.RequestId,
            JsonSerializer.Serialize(new
            {
                command.RequestId,
                command.SourceKey,
                command.EnteredBy,
                command.Justification
            }),
            ct);

        var resolved = !await HasUnresolvedGapsAsync(command.RequestId, segment, ct);
        if (resolved)
            request.Status = CreditRequestStatus.Intake.ToString().ToUpperInvariant();

        await _db.SaveChangesAsync(ct);
        return new ManualDataSubmitResult(command.RequestId, command.SourceKey, resolved);
    }

    public async Task<IReadOnlyList<ManualDataPendingItemDto>> GetPendingAsync(int take, CancellationToken ct)
    {
        var limit = Math.Clamp(take, 1, 100);
        var requests = await _db.CreditRequests.AsNoTracking()
            .Where(x => x.Status == CreditRequestStatus.AwaitingManualData.ToString().ToUpperInvariant())
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);

        var result = new List<ManualDataPendingItemDto>();
        foreach (var request in requests)
        {
            var segment = Enum.Parse<ApplicantSegment>(request.Segment, true);
            var pending = await GetPendingSourceKeysInternalAsync(request.Id, segment, ct);
            if (pending.Count == 0)
                continue;

            result.Add(new ManualDataPendingItemDto(
                request.Id,
                segment,
                request.AmountRequested,
                pending,
                request.CreatedAt));
        }

        return result;
    }

    public async Task RecordProviderFetchOutcomeAsync(
        Guid requestId,
        string sourceKey,
        bool apiSuccess,
        string? failureReason,
        IReadOnlyDictionary<string, double> metrics,
        CancellationToken ct)
    {
        var reason = ManualDataEntryPolicy.ClassifyProviderFetch(apiSuccess, metrics, sourceKey);
        await UpsertOutcomeAsync(
            requestId,
            sourceKey,
            apiSuccess,
            reason,
            failureReason,
            metrics,
            ct);
    }

    public Task RecordCrcFailureAsync(Guid requestId, string reason, CancellationToken ct) =>
        UpsertOutcomeAsync(
            requestId,
            ManualDataSources.Crc,
            apiSuccess: false,
            outcomeReason: "Failed",
            failureReason: reason,
            metrics: new Dictionary<string, double>(),
            ct);

    public Task RecordWorldCheckFailureAsync(Guid requestId, string providerReference, CancellationToken ct) =>
        UpsertOutcomeAsync(
            requestId,
            ManualDataSources.WorldCheck,
            apiSuccess: false,
            outcomeReason: "Failed",
            failureReason: providerReference,
            metrics: new Dictionary<string, double>(),
            ct);

    public async Task<CrcConsultationResult?> TryGetManualCrcAsync(Guid requestId, CancellationToken ct)
    {
        var values = await TryGetManualMetricsAsync(requestId, ManualDataSources.Crc, ct);
        if (values is null)
            return null;

        var hasIncidents = values.TryGetValue("has_active_incidents", out var incidents) && incidents >= 0.5;
        var contracts = values.TryGetValue("active_contracts", out var c) ? (int)Math.Round(c) : 0;
        return new CrcConsultationResult(
            requestId,
            hasIncidents,
            contracts,
            DateTimeOffset.UtcNow,
            "CRC-MANUAL");
    }

    public async Task<AmlManualScreeningDto?> TryGetManualAmlAsync(Guid requestId, CancellationToken ct)
    {
        var values = await TryGetManualMetricsAsync(requestId, ManualDataSources.WorldCheck, ct);
        if (values is null)
            return null;

        var sanctions = values.TryGetValue("sanctions_hit", out var s) && s >= 0.5;
        var pep = values.TryGetValue("pep_flag", out var p) && p >= 0.5;
        return new AmlManualScreeningDto(sanctions, pep, $"WC-MANUAL-{requestId:N}"[..24]);
    }

    public async Task<IReadOnlyDictionary<string, double>?> TryGetManualMetricsAsync(
        Guid requestId,
        string sourceKey,
        CancellationToken ct)
    {
        var entity = await _db.ManualProviderData.AsNoTracking()
            .FirstOrDefaultAsync(x => x.RequestId == requestId && x.SourceKey == sourceKey, ct);
        if (entity is null)
            return null;

        var parsed = DeserializeValues(entity.ValuesJson);
        return parsed.ToDictionary(
            x => x.Key,
            x => double.TryParse(x.Value, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0d);
    }

    public async Task<bool> HasUnresolvedGapsAsync(Guid requestId, ApplicantSegment segment, CancellationToken ct)
    {
        var pending = await GetPendingSourceKeysInternalAsync(requestId, segment, ct);
        return pending.Count > 0;
    }

    public async Task MarkAwaitingManualDataAsync(Guid requestId, CancellationToken ct)
    {
        var entity = await _db.CreditRequests.FirstOrDefaultAsync(x => x.Id == requestId, ct);
        if (entity is null)
            return;

        entity.Status = CreditRequestStatus.AwaitingManualData.ToString().ToUpperInvariant();
        entity.ConcurrencyVersion++;
        await AuditLogChainHelper.AppendAsync(
            _db,
            "MANUAL_DATA_REQUIRED",
            "CreditRequest",
            requestId,
            JsonSerializer.Serialize(new { requestId }),
            ct);
    }

    public async Task MarkIntakeInProgressAsync(Guid requestId, CancellationToken ct)
    {
        var entity = await _db.CreditRequests.FirstOrDefaultAsync(x => x.Id == requestId, ct);
        if (entity is null)
            return;

        entity.Status = CreditRequestStatus.KycInProgress.ToString().ToUpperInvariant();
        entity.ConcurrencyVersion++;
        await _db.SaveChangesAsync(ct);
    }

    public Task<IReadOnlyList<string>> GetPendingSourceKeysAsync(
        Guid requestId,
        ApplicantSegment segment,
        CancellationToken ct) =>
        GetPendingSourceKeysInternalAsync(requestId, segment, ct);

    private async Task<IReadOnlyList<string>> GetPendingSourceKeysInternalAsync(
        Guid requestId,
        ApplicantSegment segment,
        CancellationToken ct)
    {
        var outcomes = await _db.ProviderIntegrationOutcomes.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct);
        var manualKeys = await _db.ManualProviderData.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .Select(x => x.SourceKey)
            .ToListAsync(ct);

        var pending = new List<string>();
        foreach (var sourceKey in ManualDataEntryPolicy.ApplicableSources(segment))
        {
            var outcome = outcomes.FirstOrDefault(x => x.SourceKey == sourceKey);
            if (outcome?.OutcomeReason is null)
                continue;

            if (!manualKeys.Contains(sourceKey))
                pending.Add(sourceKey);
        }

        return pending;
    }

    private async Task UpsertOutcomeAsync(
        Guid requestId,
        string sourceKey,
        bool apiSuccess,
        string? outcomeReason,
        string? failureReason,
        IReadOnlyDictionary<string, double> metrics,
        CancellationToken ct)
    {
        var existing = await _db.ProviderIntegrationOutcomes
            .FirstOrDefaultAsync(x => x.RequestId == requestId && x.SourceKey == sourceKey, ct);

        var metricsJson = JsonSerializer.Serialize(metrics);
        if (existing is null)
        {
            _db.ProviderIntegrationOutcomes.Add(new ProviderIntegrationOutcomeEntity
            {
                Id = Guid.NewGuid(),
                RequestId = requestId,
                SourceKey = sourceKey,
                ApiSuccess = apiSuccess,
                OutcomeReason = outcomeReason,
                FailureReason = failureReason,
                MetricsJson = metricsJson,
                RecordedAt = DateTimeOffset.UtcNow
            });
        }
        else
        {
            existing.ApiSuccess = apiSuccess;
            existing.OutcomeReason = outcomeReason;
            existing.FailureReason = failureReason;
            existing.MetricsJson = metricsJson;
            existing.RecordedAt = DateTimeOffset.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
    }

    private static void ValidateValues(string sourceKey, IReadOnlyDictionary<string, string> values)
    {
        foreach (var field in ManualDataEntryPolicy.FieldDefinitions(sourceKey).Where(x => x.Required))
        {
            if (!values.TryGetValue(field.Key, out var raw) || string.IsNullOrWhiteSpace(raw))
                throw new InvalidOperationException($"Campo obrigatorio em falta: {field.Label}");
        }
    }

    private static Dictionary<string, string> DeserializeValues(string json) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();

    private static string DisplayName(string sourceKey) => sourceKey switch
    {
        ManualDataSources.Crc => "CRC / BPnet",
        ManualDataSources.WorldCheck => "World-Check (AML)",
        ManualDataSources.Yapily => "Open banking (Yapily)",
        ManualDataSources.Orbis => "Orbis BvD",
        ManualDataSources.Sabi => "SABI / Informa",
        ManualDataSources.Ies => "IES (AT)",
        ManualDataSources.Creditsafe => "Creditsafe",
        _ => sourceKey
    };
}
