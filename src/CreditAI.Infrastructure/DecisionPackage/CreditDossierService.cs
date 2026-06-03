using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.DecisionPackage;

public sealed class CreditDossierService : ICreditDossierService
{
    private readonly CreditAiDbContext _db;
    private readonly ICreditRequestIntakeService _intake;
    private readonly ICreditDecisionPackageService _packages;
    private readonly ISolvencyAssessor _solvency;
    private readonly IAmlScreeningService _aml;
    private readonly IApplicantExplanationService _explanations;

    public CreditDossierService(
        CreditAiDbContext db,
        ICreditRequestIntakeService intake,
        ICreditDecisionPackageService packages,
        ISolvencyAssessor solvency,
        IAmlScreeningService aml,
        IApplicantExplanationService explanations)
    {
        _db = db;
        _intake = intake;
        _packages = packages;
        _solvency = solvency;
        _aml = aml;
        _explanations = explanations;
    }

    public async Task<CreditDossierDto?> GetDossierAsync(Guid requestId, CancellationToken ct)
    {
        var request = await _intake.GetByIdAsync(requestId, ct);
        if (request is null)
            return null;

        var package = await _packages.GetProcessPackageAsync(requestId, ct);
        var solvency = await _solvency.GetByRequestIdAsync(requestId, ct);
        var amlCase = await _aml.GetCaseByRequestIdAsync(requestId, ct);

        ApplicantExplanationDto? explanation = null;
        if (package?.FinalDecisionId is not null)
            explanation = await _explanations.GetByRequestIdAsync(requestId, ct);

        var scoreEntity = (await _db.CreditScores.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .ToListAsync(ct))
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefault();

        CreditScoreDetailDto? scoreDetail = null;
        if (scoreEntity is not null)
        {
            var reasonCodes = new List<ReasonCodeDto>();
            var legacy = JsonSerializer.Deserialize<List<ReasonCode>>(scoreEntity.ReasonCodesJson);
            if (legacy is not null)
                reasonCodes = legacy.Select(r => new ReasonCodeDto(r.Code, r.Description, r.Weight)).ToList();

            var shap = JsonSerializer.Deserialize<Dictionary<string, double>>(scoreEntity.ShapValuesJson)
                ?? new Dictionary<string, double>();

            scoreDetail = new CreditScoreDetailDto(
                scoreEntity.Id,
                scoreEntity.ScorePoints,
                (double)scoreEntity.Pd12m,
                scoreEntity.RiskClass,
                scoreEntity.ModelVersion,
                scoreEntity.FeatureSnapshotHash,
                reasonCodes,
                shap,
                scoreEntity.ChallengerVersion,
                scoreEntity.ChallengerPd12m.HasValue ? (double)scoreEntity.ChallengerPd12m.Value : null);
        }

        var pipelineLogs = await _db.AuditLogs.AsNoTracking()
            .Where(x => x.EntityId == requestId && x.EventType.StartsWith("PIPELINE_"))
            .OrderBy(x => x.EventAt)
            .ToListAsync(ct);

        var pipelineSteps = pipelineLogs
            .Select(x => new PipelineStepDto(
                x.EventType.StartsWith("PIPELINE_", StringComparison.Ordinal)
                    ? x.EventType["PIPELINE_".Length..]
                    : x.EventType,
                x.EventType,
                x.EventAt,
                SummarizePayload(x.PayloadJson)))
            .ToList();

        return new CreditDossierDto(
            requestId,
            request,
            package,
            scoreDetail,
            explanation,
            solvency,
            amlCase,
            pipelineSteps,
            []);
    }

    private static string SummarizePayload(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return string.Empty;
        return json.Length <= 120 ? json : json[..117] + "...";
    }
}
