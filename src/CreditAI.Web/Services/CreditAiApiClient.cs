using System.Net.Http.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;

namespace CreditAI.Web.Services;

public sealed class CreditAiApiClient
{
    private readonly HttpClient _http;

    public CreditAiApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<IReadOnlyList<CreditRequestDto>> GetLatestCreditRequestsAsync(int take, CancellationToken ct)
    {
        var data = await _http.GetFromJsonAsync<List<CreditRequestDto>>($"/api/credit-requests?take={take}", ct);
        return data ?? [];
    }

    public async Task<CreditRequestDto> CreateCreditRequestAsync(
        Guid tenantId,
        ApplicantType applicantType,
        ApplicantSegment segment,
        decimal amountRequested,
        int termMonths,
        string purpose,
        CreditRequestConsents consents,
        string? subjectTaxId,
        ApplicantMarket? applicantMarket,
        CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/credit-requests", new
        {
            TenantId = tenantId,
            ApplicantType = applicantType,
            Segment = segment,
            AmountRequested = amountRequested,
            TermMonths = termMonths,
            Purpose = purpose,
            Consents = consents,
            SubjectTaxId = subjectTaxId,
            ApplicantMarket = applicantMarket
        }, ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<CreditRequestDto>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Resposta inválida ao criar pedido.");
    }

    public async Task<CreditDecisionSnapshot> GetCreditDecisionAsync(Guid requestId, CancellationToken ct)
    {
        var dto = await _http.GetFromJsonAsync<CreditDecisionSnapshot>($"/api/credit-decisions/{requestId}", ct);
        return dto ?? throw new InvalidOperationException("Resposta inv?lida ao obter decis?o.");
    }

    public async Task<CreditProcessPackageDto?> GetCreditProcessPackageAsync(Guid requestId, CancellationToken ct)
    {
        var response = await _http.GetAsync($"/api/credit-packages/{requestId}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CreditProcessPackageDto>(cancellationToken: ct);
    }

    public async Task<CreditFinalDecisionDto> FinalizeCreditDecisionAsync(
        Guid requestId,
        string decidedBy,
        string decision,
        string justification,
        int reviewDurationMs,
        bool overrideFlag,
        bool useAiRecommendationWhenAligned,
        CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync($"/api/credit-packages/{requestId}/finalize", new
        {
            DecidedBy = decidedBy,
            Decision = decision,
            Justification = justification,
            ReviewDurationMs = reviewDurationMs,
            OverrideFlag = overrideFlag,
            UseAiRecommendationWhenAligned = useAiRecommendationWhenAligned
        }, ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<CreditFinalDecisionDto>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Resposta invalida ao finalizar decisao.");
    }

    public async Task EnqueueHumanReviewAsync(Guid requestId, string reviewer, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/human-review/queue", new
        {
            RequestId = requestId,
            Reviewer = reviewer
        }, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IReadOnlyList<HumanReviewQueueItemDto>> GetHumanReviewQueueAsync(CancellationToken ct)
    {
        var data = await _http.GetFromJsonAsync<List<HumanReviewQueueItemDto>>("/api/human-review/queue", ct);
        return data ?? [];
    }

    public async Task<IReadOnlyList<HumanReviewDecisionHistoryDto>> GetHumanReviewHistoryAsync(int take, CancellationToken ct)
    {
        var data = await _http.GetFromJsonAsync<List<HumanReviewDecisionHistoryDto>>($"/api/human-review/history?take={take}", ct);
        return data ?? [];
    }

    public async Task<HumanReviewDecisionDto> RegisterHumanReviewDecisionAsync(
        Guid requestId,
        string reviewer,
        string decision,
        string justification,
        int reviewDurationMs,
        bool overrideFlag,
        CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/human-review/decisions", new
        {
            RequestId = requestId,
            Reviewer = reviewer,
            Decision = decision,
            Justification = justification,
            ReviewDurationMs = reviewDurationMs,
            OverrideFlag = overrideFlag
        }, ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<HumanReviewDecisionDto>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Resposta inv?lida ao registar decis?o.");
    }

    public async Task<IReadOnlyList<HumanReviewDecisionDto>> RegisterBatchHumanReviewDecisionAsync(
        Guid batchId,
        IReadOnlyList<Guid> requestIds,
        string decision,
        string justification,
        int reviewDurationMs,
        bool overrideFlag,
        CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/human-review/decisions/batch", new
        {
            BatchId = batchId,
            RequestIds = requestIds,
            Decision = decision,
            Justification = justification,
            ReviewDurationMs = reviewDurationMs,
            OverrideFlag = overrideFlag
        }, ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<List<HumanReviewDecisionDto>>(cancellationToken: ct);
        return dto ?? [];
    }

    public async Task<AuditLogSearchResultDto> SearchAuditLogAsync(
        string? eventType,
        Guid? entityId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int skip,
        int take,
        CancellationToken ct)
    {
        var query = BuildAuditQuery(eventType, entityId, from, to, take);
        query["skip"] = skip.ToString();
        var url = QueryHelpers.AddQueryString("/api/audit-log", query!);
        var dto = await _http.GetFromJsonAsync<AuditLogSearchResultDto>(url, ct);
        return dto ?? new AuditLogSearchResultDto(0, skip, take, []);
    }

    public async Task<(byte[] Content, string? Sha256Header)> ExportAuditLogAsync(
        string format,
        string? eventType,
        Guid? entityId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int take,
        CancellationToken ct)
    {
        var query = BuildAuditQuery(eventType, entityId, from, to, take);
        var endpoint = string.Equals(format, "json", StringComparison.OrdinalIgnoreCase)
            ? "/api/audit-log/export/json"
            : "/api/audit-log/export/csv";
        var url = QueryHelpers.AddQueryString(endpoint, query!);

        var response = await _http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        response.Headers.TryGetValues("X-Export-SHA256", out var hashValues);
        var hash = hashValues?.FirstOrDefault();
        return (bytes, hash);
    }

    public async Task<IReadOnlyList<ModelDriftAlertDto>> GetModelDriftAlertsAsync(ApplicantSegment? segment, int take, CancellationToken ct)
    {
        var url = segment.HasValue
            ? $"/api/models/drift-alerts?segment={segment.Value}&take={take}"
            : $"/api/models/drift-alerts?take={take}";
        var data = await _http.GetFromJsonAsync<List<ModelDriftAlertDto>>(url, ct);
        return data ?? [];
    }

    public async Task<IReadOnlyList<ModelRegistryEntryDto>> GetModelRegistryAsync(ApplicantSegment? segment, CancellationToken ct)
    {
        var url = segment.HasValue ? $"/api/models?segment={segment.Value}" : "/api/models";
        var data = await _http.GetFromJsonAsync<List<ModelRegistryEntryDto>>(url, ct);
        return data ?? [];
    }

    public async Task<ApplicantExplanationDto?> GetApplicantExplanationAsync(Guid requestId, CancellationToken ct)
    {
        var response = await _http.GetAsync($"/api/explanations/by-request/{requestId}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ApplicantExplanationDto>(cancellationToken: ct);
    }

    public async Task<ModelBacktestReportDto> RunModelBacktestAsync(Guid modelId, string runBy, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync($"/api/models/{modelId}/backtest", new { RunBy = runBy }, ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<ModelBacktestReportDto>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Resposta invalida ao executar backtest.");
    }

    public async Task<IReadOnlyList<ModelBacktestReportDto>> GetModelBacktestsAsync(Guid? modelId, int take, CancellationToken ct)
    {
        var url = modelId.HasValue ? $"/api/models/backtests?modelId={modelId}&take={take}" : $"/api/models/backtests?take={take}";
        var data = await _http.GetFromJsonAsync<List<ModelBacktestReportDto>>(url, ct);
        return data ?? [];
    }

    public async Task<ModelRegistryEntryDto> RegisterModelDraftAsync(
        ApplicantSegment segment,
        string modelVersion,
        string validationSummary,
        string createdBy,
        string modelCardUri,
        ModelMetricsDto metrics,
        bool fairnessPassed,
        string independentValidatedBy,
        CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/models", new
        {
            Segment = segment,
            ModelVersion = modelVersion,
            ValidationSummary = validationSummary,
            CreatedBy = createdBy,
            ModelCardUri = modelCardUri,
            Metrics = metrics,
            FairnessPassed = fairnessPassed,
            IndependentValidatedBy = independentValidatedBy
        }, ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<ModelRegistryEntryDto>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Resposta inv?lida ao registar modelo.");
    }

    public async Task<ModelRegistryEntryDto> ApproveModelAsync(Guid modelId, string approvedBy, string approvalNotes, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/models/approve", new
        {
            ModelId = modelId,
            ApprovedBy = approvedBy,
            ApprovalNotes = approvalNotes
        }, ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<ModelRegistryEntryDto>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Resposta inv?lida ao aprovar modelo.");
    }

    public async Task<IReadOnlyList<AmlCaseDto>> GetAmlCasesAsync(int take, CancellationToken ct)
    {
        var data = await _http.GetFromJsonAsync<List<AmlCaseDto>>($"/api/aml/cases?take={take}", ct);
        return data ?? [];
    }

    public async Task<AmlCaseDto> ReportAmlToUifAsync(Guid caseId, string reportedBy, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync($"/api/aml/cases/{caseId}/uif-report", new { ReportedBy = reportedBy }, ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<AmlCaseDto>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Resposta invalida ao reportar caso AML a UIF.");
    }

    public async Task<RiskDashboardKpisDto> GetRiskDashboardKpisAsync(Guid? tenantId, CancellationToken ct)
    {
        var url = tenantId.HasValue
            ? $"/api/risk-dashboard/kpis?tenantId={tenantId}"
            : "/api/risk-dashboard/kpis";
        var dto = await _http.GetFromJsonAsync<RiskDashboardKpisDto>(url, ct);
        return dto ?? throw new InvalidOperationException("Resposta invalida no dashboard de risco.");
    }

    public async Task<OperationalHealthReportDto> GetOperationalHealthAsync(CancellationToken ct)
    {
        var dto = await _http.GetFromJsonAsync<OperationalHealthReportDto>("/api/ops/providers-health", ct);
        return dto ?? throw new InvalidOperationException("Resposta invalida no health de providers.");
    }

    public async Task<CirbeExportDto> GetCirbeExportAsync(DateTimeOffset? from, DateTimeOffset? to, Guid? tenantId, CancellationToken ct)
    {
        var query = new Dictionary<string, string?>();
        if (from.HasValue) query["from"] = from.Value.ToString("O");
        if (to.HasValue) query["to"] = to.Value.ToString("O");
        if (tenantId.HasValue) query["tenantId"] = tenantId.Value.ToString();
        var url = QueryHelpers.AddQueryString("/api/regulatory/cirbe-export", query);
        var dto = await _http.GetFromJsonAsync<CirbeExportDto>(url, ct);
        return dto ?? throw new InvalidOperationException("Resposta invalida na exportacao CIRBE.");
    }

    public async Task<IReadOnlyList<EarlyWarningSignalDto>> GetEarlyWarningSignalsAsync(int take, CancellationToken ct)
    {
        var data = await _http.GetFromJsonAsync<List<EarlyWarningSignalDto>>($"/api/monitoring/signals?take={take}", ct);
        return data ?? [];
    }

    public async Task<IReadOnlyList<WatchlistEntryDto>> GetWatchlistAsync(int take, CancellationToken ct)
    {
        var data = await _http.GetFromJsonAsync<List<WatchlistEntryDto>>($"/api/monitoring/watchlist?take={take}", ct);
        return data ?? [];
    }

    public async Task<EarlyWarningEvaluationResult> EvaluateEarlyWarningAsync(Guid requestId, CancellationToken ct)
    {
        var response = await _http.PostAsync($"/api/monitoring/evaluate/{requestId}", null, ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<EarlyWarningEvaluationResult>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Resposta invalida na avaliacao EWI.");
    }

    public async Task<CrcMonthlyReportResult> SubmitCrcMonthlyReportAsync(
        int reportYear,
        int reportMonth,
        IReadOnlyList<CrcMonthlyReportEntryRequest> entries,
        CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/regulatory/crc/monthly-report", new
        {
            ReportYear = reportYear,
            ReportMonth = reportMonth,
            Entries = entries.Select(e => new { e.RequestId, e.ExposureAmount }).ToList()
        }, ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<CrcMonthlyReportResult>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Resposta invalida no reporte CRC.");
    }

    public async Task<SupervisorExportDto> GetSupervisorExportAsync(
        DateTimeOffset? from,
        DateTimeOffset? to,
        int maxDecisions,
        CancellationToken ct)
    {
        var query = new Dictionary<string, string?>
        {
            ["maxDecisions"] = maxDecisions.ToString()
        };
        if (from.HasValue)
            query["from"] = from.Value.ToString("O");
        if (to.HasValue)
            query["to"] = to.Value.ToString("O");
        var url = QueryHelpers.AddQueryString("/api/regulatory/supervisor-export", query);
        var dto = await _http.GetFromJsonAsync<SupervisorExportDto>(url, ct);
        return dto ?? throw new InvalidOperationException("Resposta invalida na exportacao supervisor.");
    }

    public async Task<CreditDossierDto?> GetDossierAsync(Guid requestId, CancellationToken ct)
    {
        var response = await _http.GetAsync($"/api/dossier/{requestId}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CreditDossierDto>(cancellationToken: ct);
    }

    public async Task<(byte[] Content, string FileName)> ExportGoAmlAsync(Guid amlCaseId, CancellationToken ct)
    {
        var response = await _http.GetAsync($"/api/aml/cases/{amlCaseId}/goaml-export", ct);
        response.EnsureSuccessStatusCode();
        var bytes = await response.Content.ReadAsByteArrayAsync(ct);
        var fileName = response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? $"goaml-{amlCaseId:N}.xml";
        return (bytes, fileName);
    }

    public async Task<SolvencyAssessmentDto?> GetSolvencyAssessmentAsync(Guid requestId, CancellationToken ct)
    {
        var response = await _http.GetAsync($"/api/solvency/{requestId}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<SolvencyAssessmentDto>(cancellationToken: ct);
    }

    public async Task<IReadOnlyList<ManualDataPendingItemDto>> GetManualDataPendingAsync(int take, CancellationToken ct)
    {
        var response = await _http.GetAsync($"/api/manual-data/pending?take={take}", ct);
        response.EnsureSuccessStatusCode();
        var data = await response.Content.ReadFromJsonAsync<List<ManualDataPendingItemDto>>(cancellationToken: ct);
        return data ?? [];
    }

    public async Task<ManualDataEntryFormDto> GetManualDataFormAsync(Guid requestId, CancellationToken ct)
    {
        var dto = await _http.GetFromJsonAsync<ManualDataEntryFormDto>($"/api/manual-data/{requestId}/form", ct);
        return dto ?? throw new InvalidOperationException("Formulario manual indisponivel.");
    }

    public async Task<ManualDataSubmitResult> SubmitManualDataAsync(
        Guid requestId,
        string sourceKey,
        string enteredBy,
        string justification,
        IReadOnlyDictionary<string, string> values,
        CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync($"/api/manual-data/{requestId}/submit", new
        {
            SourceKey = sourceKey,
            EnteredBy = enteredBy,
            Justification = justification,
            Values = values
        }, ct);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ManualDataSubmitResult>(cancellationToken: ct);
        return result ?? throw new InvalidOperationException("Resposta invalida ao submeter dados manuais.");
    }

    // Sobrecarga simplificada para telas de entrada manual específicas
    public Task<ManualDataSubmitResult> SubmitManualDataAsync(
        Guid requestId,
        string sourceKey,
        IReadOnlyDictionary<string, string> fields,
        string justification,
        CancellationToken ct) =>
        SubmitManualDataAsync(requestId, sourceKey, "analyst@creditai.local", justification, fields, ct);

    public async Task<BuildCreditDecisionResult> BuildCreditDecisionAsync(Guid requestId, CancellationToken ct)
    {
        var response = await _http.GetAsync($"/api/credit-decisions/{requestId}", ct);
        if ((int)response.StatusCode == StatusCodes.Status422UnprocessableEntity)
        {
            return new BuildCreditDecisionResult(null, true);
        }

        response.EnsureSuccessStatusCode();
        var snapshot = await response.Content.ReadFromJsonAsync<CreditDecisionSnapshot>(cancellationToken: ct);
        return new BuildCreditDecisionResult(snapshot, false);
    }

    public async Task<ResumePipelineResult> ResumePipelineAfterManualDataAsync(Guid requestId, CancellationToken ct)
    {
        var response = await _http.PostAsync($"/api/manual-data/{requestId}/resume-pipeline", null, ct);
        if ((int)response.StatusCode == StatusCodes.Status422UnprocessableEntity)
            return new ResumePipelineResult(null, true);

        response.EnsureSuccessStatusCode();
        var snapshot = await response.Content.ReadFromJsonAsync<CreditDecisionSnapshot>(cancellationToken: ct);
        return new ResumePipelineResult(snapshot, false);
    }

    public async Task<ProcessDocumentResultDto> ProcessDocumentAsync(
        Guid requestId,
        string sourceKey,
        string segment,
        byte[] fileBytes,
        string fileName,
        CancellationToken ct = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent(fileBytes), "File", fileName);
        content.Add(new StringContent(sourceKey), "SourceKey");
        content.Add(new StringContent(segment), "Segment");

        var response = await _http.PostAsync($"/api/documents/{requestId}/process", content, ct);
        response.EnsureSuccessStatusCode();

        var apiResult = await response.Content.ReadFromJsonAsync<DocumentProcessingApiResult>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Resposta inválida ao processar documento.");

        var ocrResult = apiResult.Success && !string.IsNullOrWhiteSpace(apiResult.ExtractedText)
            ? new OcrResultDto(apiResult.ExtractedText, apiResult.OcrConfidence)
            : null;

        var parsedFields = apiResult.ExtractedFields?.ToDictionary(kv => kv.Key, kv => kv.Value);

        return new ProcessDocumentResultDto(
            apiResult.Success,
            apiResult.ExtractionId,
            apiResult.SourceKey,
            ocrResult,
            parsedFields,
            apiResult.ErrorMessage,
            apiResult.ParsingConfidence);
    }

    public async Task<IReadOnlyList<DocumentExtractionDto>> ListDocumentExtractionsAsync(
        Guid requestId,
        CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"/api/documents/{requestId}/extractions", ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<DocumentExtractionDto>>(cancellationToken: ct) ?? [];
    }

    public async Task<DocumentExtractionDto?> GetDocumentExtractionAsync(Guid extractionId, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"/api/documents/extractions/{extractionId}", ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DocumentExtractionDto>(cancellationToken: ct);
    }

    public async Task<DocumentExtractionDto> UpdateDocumentExtractionAsync(
        Guid extractionId,
        string extractedText,
        IReadOnlyDictionary<string, string> fields,
        CancellationToken ct = default)
    {
        var response = await _http.PutAsJsonAsync(
            $"/api/documents/extractions/{extractionId}",
            new { ExtractedText = extractedText, ExtractedFields = fields },
            ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DocumentExtractionDto>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Resposta inválida ao guardar rascunho.");
    }

    public async Task<DocumentExtractionDto> SubmitDocumentExtractionAsync(
        Guid extractionId,
        string enteredBy,
        string justification,
        IReadOnlyDictionary<string, string> fields,
        CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync(
            $"/api/documents/extractions/{extractionId}/submit",
            new { EnteredBy = enteredBy, Justification = justification, ExtractedFields = fields },
            ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DocumentExtractionDto>(cancellationToken: ct)
            ?? throw new InvalidOperationException("Resposta inválida ao submeter extração.");
    }

    private sealed record DocumentProcessingApiResult(
        bool Success,
        Guid? ExtractionId,
        string SourceKey,
        string ExtractedText,
        Dictionary<string, string>? ExtractedFields,
        string? ErrorMessage,
        double OcrConfidence,
        double ParsingConfidence);

    public sealed record OcrResultDto(string Text, double Confidence);

    public sealed record ProcessDocumentResultDto(
        bool Success,
        Guid? ExtractionId,
        string SourceKey,
        OcrResultDto? OcrResult,
        Dictionary<string, string>? ParsedFields,
        string? ErrorMessage,
        double ParsingConfidence);

    public sealed record DocumentExtractionDto(
        Guid Id,
        Guid RequestId,
        string SourceKey,
        string FileName,
        string Status,
        string ExtractedText,
        Dictionary<string, string> ExtractedFields,
        string PayloadJson,
        double OcrConfidence,
        double ParsingConfidence,
        string? ParsingError,
        string? Justification,
        string? EnteredBy,
        DateTimeOffset CreatedAt,
        DateTimeOffset? SubmittedAt);
    
    public async Task<CreditRequestDto> GetCreditRequestByIdAsync(Guid requestId, CancellationToken ct)
    {
        var response = await _http.GetAsync($"/api/credit-requests/{requestId}", ct);
        response.EnsureSuccessStatusCode();
        var dto = await response.Content.ReadFromJsonAsync<CreditRequestDto>(cancellationToken: ct);
        return dto ?? throw new InvalidOperationException("Resposta inválida ao buscar pedido.");
    }

    private static Dictionary<string, string?> BuildAuditQuery(
        string? eventType,
        Guid? entityId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int take)
    {
        var query = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(eventType))
            query["eventType"] = eventType;
        if (entityId.HasValue)
            query["entityId"] = entityId.Value.ToString();
        if (from.HasValue)
            query["from"] = from.Value.ToString("O");
        if (to.HasValue)
            query["to"] = to.Value.ToString("O");
        query["take"] = Math.Clamp(take, 1, 5000).ToString();
        return query;
    }
}
