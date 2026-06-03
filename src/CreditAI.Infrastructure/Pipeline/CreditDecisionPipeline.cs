using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.ModelRisk;
using CreditAI.Infrastructure.Persistence;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace CreditAI.Infrastructure.Pipeline;

public sealed class CreditDecisionPipeline : ICreditDecisionPipeline
{
    private readonly IScoringEngine _scoringEngine;
    private readonly INarrativeWriter _narrativeWriter;
    private readonly ICreditRequestIntakeService _creditRequestIntakeService;
    private readonly ICrcGateway _crcGateway;
    private readonly IReadOnlyList<IDataProvider> _dataProviders;
    private readonly CreditAiDbContext _dbContext;
    private readonly IModelRegistryService _modelRegistryService;
    private readonly IAmlScreeningService _amlScreeningService;
    private readonly ISolvencyAssessor _solvencyAssessor;
    private readonly ICreditDecisionPackageService _packageService;
    private readonly IChallengerScoringEngine _challengerScoringEngine;
    private readonly IModelDriftMonitor _modelDriftMonitor;
    private readonly ModelRiskOptions _modelRiskOptions;

    public CreditDecisionPipeline(
        IScoringEngine scoringEngine,
        INarrativeWriter narrativeWriter,
        ICreditRequestIntakeService creditRequestIntakeService,
        ICrcGateway crcGateway,
        IEnumerable<IDataProvider> dataProviders,
        CreditAiDbContext dbContext,
        IModelRegistryService modelRegistryService,
        IAmlScreeningService amlScreeningService,
        ISolvencyAssessor solvencyAssessor,
        ICreditDecisionPackageService packageService,
        IChallengerScoringEngine challengerScoringEngine,
        IModelDriftMonitor modelDriftMonitor,
        IOptions<ModelRiskOptions> modelRiskOptions)
    {
        _scoringEngine = scoringEngine;
        _narrativeWriter = narrativeWriter;
        _creditRequestIntakeService = creditRequestIntakeService;
        _crcGateway = crcGateway;
        _dataProviders = dataProviders.ToList();
        _dbContext = dbContext;
        _modelRegistryService = modelRegistryService;
        _amlScreeningService = amlScreeningService;
        _solvencyAssessor = solvencyAssessor;
        _packageService = packageService;
        _challengerScoringEngine = challengerScoringEngine;
        _modelDriftMonitor = modelDriftMonitor;
        _modelRiskOptions = modelRiskOptions.Value;
    }

    public async Task<CreditDecisionSnapshot> BuildDecisionSnapshotAsync(Guid requestId, CancellationToken ct)
    {
        var request = await _creditRequestIntakeService.GetByIdAsync(requestId, ct);
        if (request is null)
            throw new InvalidOperationException("Pedido de credito nao encontrado.");

        CrcConsultationResult crcResult;
        try
        {
            crcResult = await _crcGateway.ConsultAsync(requestId, ct);
            await AppendCrcConsultAuditLogAsync(crcResult, ct);
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (CrcConsultationUnavailableException ex)
        {
            await EscalateToHumanReviewAsync(
                requestId,
                riskClass: "UNKNOWN",
                recommendation: "CRC indisponivel - revisao humana obrigatoria",
                auditEventType: "CRC_CONSULTATION_FAILED",
                auditPayload: new { requestId, reason = ex.Message },
                ct);
            throw new InvalidOperationException(
                "Fonte regulatoria CRC indisponivel; pedido escalado para revisao humana.",
                ex);
        }

        var amlResult = await _amlScreeningService.ScreenAsync(
            new AmlScreeningCommand(
                requestId,
                request.ApplicantType.ToString(),
                request.Segment.ToString(),
                request.AmountRequested,
                request.Purpose),
            ct);

        if (amlResult.PipelineBlocked)
        {
            await EscalateToHumanReviewAsync(
                requestId,
                riskClass: "BLOCKED",
                recommendation: "Match positivo de sancoes - caso AML; credito bloqueado",
                auditEventType: "AML_SANCTIONS_BLOCKED",
                auditPayload: new
                {
                    requestId,
                    amlResult.CaseId,
                    amlResult.RiskRating,
                    amlResult.SanctionsHit
                },
                ct);
            throw new InvalidOperationException(
                "Match positivo de sancoes; pipeline bloqueado e caso AML aberto.");
        }

        decimal? openBankingMonthlyIncome = null;
        var openBankingUsed = false;
        double? openBankingStabilityIndex = null;
        ProviderFetchResult? openBankingFetch = null;
        var openBankingProvider = _dataProviders.FirstOrDefault(p =>
            string.Equals(p.ProviderName, "Yapily-STUB", StringComparison.OrdinalIgnoreCase));

        if (openBankingProvider is not null
            && openBankingProvider.SupportedSegments.Contains(request.Segment.ToString(), StringComparer.OrdinalIgnoreCase))
        {
            openBankingFetch = await openBankingProvider.FetchAsync(
                new DataProviderFetchCommand(
                    requestId,
                    requestId.ToString("N"),
                    request.Segment.ToString(),
                    request.ApplicantType.ToString()),
                ct);

            if (openBankingFetch.Success)
            {
                openBankingUsed = true;
                if (openBankingFetch.Metrics.TryGetValue("monthly_net_income", out var monthly))
                    openBankingMonthlyIncome = (decimal)monthly;
                if (openBankingFetch.Metrics.TryGetValue("income_stability_index", out var stability))
                    openBankingStabilityIndex = stability;
            }

            await AppendAuditLogAsync(
                "OPEN_BANKING_FETCHED",
                "CreditRequest",
                requestId,
                JsonSerializer.Serialize(new
                {
                    requestId,
                    openBankingFetch.ProviderName,
                    openBankingFetch.Success,
                    openBankingFetch.FailureReason,
                    openBankingFetch.FetchedAt
                }),
                ct);
            await _dbContext.SaveChangesAsync(ct);
        }

        var normalizedAmount = Math.Clamp((double)(request.AmountRequested / 200000m), 0.05, 0.95);
        var normalizedTerm = Math.Clamp(request.TermMonths / 120.0, 0.1, 0.95);
        var segmentShift = request.Segment switch
        {
            ApplicantSegment.Consumer => 0.02,
            ApplicantSegment.Sme => 0.06,
            ApplicantSegment.Corporate => 0.09,
            _ => 0.04
        };

        var crcIncidentFactor = crcResult.HasActiveIncidents ? 1 : 0;
        var externalIncidents = Math.Max(crcIncidentFactor, crcResult.ActiveContracts >= 3 ? 2 : 1);

        var incomeStability = Math.Clamp(0.9 - normalizedTerm * 0.35 - segmentShift, 0.35, 0.95);
        if (openBankingStabilityIndex is not null)
            incomeStability = Math.Clamp((incomeStability + openBankingStabilityIndex.Value) / 2.0, 0.35, 0.95);

        var featureValues = new Dictionary<string, double>
        {
            ["debt_ratio"] = Math.Clamp(0.12 + normalizedAmount * 0.55 + segmentShift, 0.1, 0.9),
            ["income_stability"] = incomeStability,
            ["external_incidents_12m"] = externalIncidents
        };

        if (request.Segment is ApplicantSegment.Sme or ApplicantSegment.Corporate)
        {
            featureValues["leverage_ratio"] = Math.Clamp(0.2 + normalizedAmount * 0.6 + segmentShift, 0.15, 0.95);
            featureValues["sector_risk"] = Math.Clamp(0.25 + (Math.Abs(requestId.GetHashCode()) % 8) * 0.05, 0.2, 0.75);
        }

        var features = new FeatureVector(featureValues)
        {
            SnapshotHash = $"{requestId:N}"
        };

        var approvedModel = await _modelRegistryService.GetCurrentApprovedAsync(request.Segment, ct);
        if (approvedModel is null)
        {
            await EscalateToHumanReviewAsync(
                requestId,
                riskClass: "UNKNOWN",
                recommendation: $"Sem modelo aprovado para segmento {request.Segment} ? revisao humana obrigatoria",
                auditEventType: "MODEL_NOT_APPROVED_FOR_SEGMENT",
                auditPayload: new { requestId, segment = request.Segment.ToString() },
                ct);
            throw new InvalidOperationException(
                $"Nenhum modelo aprovado no registry para o segmento {request.Segment}.");
        }

        var scoringRequest = new ScoringRequest(features, request.Segment, approvedModel.ModelVersion);
        var challengerRequest = new ScoringRequest(features, request.Segment);
        var score = _scoringEngine.Score(scoringRequest);
        var challengerScore = _challengerScoringEngine.Score(challengerRequest);
        var outputModelVersion = approvedModel.ModelVersion;

        var drift = await _modelDriftMonitor.RecordAndEvaluateAsync(
            new ModelDriftEvaluationCommand(
                requestId,
                request.Segment,
                features,
                score,
                challengerScore),
            ct);

        if (drift.PdDivergenceAlertTriggered)
        {
            await EscalateToHumanReviewAsync(
                requestId,
                score.RiskClass.ToString().ToUpperInvariant(),
                $"Divergencia challenger PD ({drift.PdDivergence:P2}) acima do limiar",
                "CHALLENGER_DIVERGENCE",
                new
                {
                    requestId,
                    drift.PdDivergence,
                    Threshold = _modelRiskOptions.PdDivergenceThreshold,
                    PrimaryPd12m = score.Pd12m,
                    ChallengerPd12m = challengerScore.Pd12m
                },
                ct);
        }

        if (drift.PsiAlertTriggered)
        {
            await EscalateToHumanReviewAsync(
                requestId,
                score.RiskClass.ToString().ToUpperInvariant(),
                $"PSI de drift ({drift.PsiScore:F3}) acima do limiar ? reavaliacao de modelo",
                "MODEL_DRIFT_PSI",
                new { requestId, drift.PsiScore, drift.FeaturePsi },
                ct);
        }

        var solvency = await _solvencyAssessor.AssessAsync(
            new SolvencyAssessmentCommand(
                requestId,
                request.ApplicantType.ToString(),
                request.Segment.ToString(),
                request.AmountRequested,
                request.TermMonths,
                request.Purpose,
                crcResult.ActiveContracts,
                crcResult.HasActiveIncidents,
                openBankingMonthlyIncome,
                openBankingUsed),
            ct);

        if (solvency.RequiresHumanReview)
        {
            await EscalateToHumanReviewAsync(
                requestId,
                score.RiskClass.ToString().ToUpperInvariant(),
                "Teste de esforco (solvabilidade) nao superado - revisao humana obrigatoria",
                "SOLVENCY_STRESS_REVIEW",
                new { requestId, solvency.Dsti, solvency.Lti, solvency.StressPass },
                ct);
        }

        var suggestedLimit = score.RiskClass is RiskClass.Low ? 50000m : 20000m;
        if (!solvency.StressPass)
            suggestedLimit = Math.Min(suggestedLimit, 10000m);

        var proposal = new CreditProposal(
            SuggestedLimit: suggestedLimit,
            TermMonths: score.RiskClass is RiskClass.VeryHigh ? 24 : 48,
            RateSpreadBps: score.RiskClass is RiskClass.Low ? 180 : 320,
            DecisionRecommendation: ResolveRecommendation(score, solvency));

        var narrativeResult = await _narrativeWriter.WriteDossierAsync(score, proposal, ct);
        var aiRecommendation = proposal.DecisionRecommendation;

        var persisted = await _packageService.PersistScoreAndProposalAsync(
            new PersistCreditPackageCommand(
                requestId,
                score,
                outputModelVersion,
                proposal,
                narrativeResult.Narrative,
                narrativeResult.IsGrounded,
                narrativeResult.LlmModelVersion,
                aiRecommendation,
                challengerScore.ModelVersion,
                challengerScore.Pd12m),
            ct);

        return new CreditDecisionSnapshot(
            requestId,
            score.ScorePoints,
            score.Pd12m,
            score.RiskClass.ToString().ToUpperInvariant(),
            outputModelVersion,
            score.ReasonCodes.Select(r => r.Description).ToList(),
            narrativeResult.Narrative,
            narrativeResult.IsGrounded,
            amlResult.RiskRating,
            AmlSanctionsClear: !amlResult.SanctionsHit,
            amlResult.PepFlag,
            solvency.Dsti,
            solvency.Lti,
            solvency.StressPass,
            persisted.ScoreId,
            persisted.ProposalId,
            persisted.AiRecommendation,
            persisted.ProcessStatus,
            challengerScore.ModelVersion,
            challengerScore.Pd12m,
            drift.PdDivergence,
            drift.PsiScore,
            drift.PsiAlertTriggered || drift.PdDivergenceAlertTriggered);
    }

    private static string ResolveRecommendation(ScoreResult score, SolvencyAssessmentResult solvency)
    {
        if (score.RiskClass is RiskClass.VeryHigh)
            return "CONDITIONAL";

        if (!solvency.StressPass)
            return "CONDITIONAL";

        return "APPROVED";
    }

    private async Task EscalateToHumanReviewAsync(
        Guid requestId,
        string riskClass,
        string recommendation,
        string auditEventType,
        object auditPayload,
        CancellationToken ct)
    {
        var requestEntity = await _dbContext.CreditRequests.FirstOrDefaultAsync(x => x.Id == requestId, ct);
        if (requestEntity is not null)
        {
            requestEntity.Status = CreditRequestStatus.HumanReview.ToString().ToUpperInvariant();
            requestEntity.ConcurrencyVersion++;
        }

        var existingCase = await _dbContext.HumanReviewCases
            .FirstOrDefaultAsync(x => x.RequestId == requestId, ct);

        if (existingCase is null)
        {
            _dbContext.HumanReviewCases.Add(new HumanReviewCaseEntity
            {
                RequestId = requestId,
                ScorePoints = 0,
                RiskClass = riskClass,
                Recommendation = recommendation,
                Reviewer = "system@creditai.local",
                CreatedAt = DateTimeOffset.UtcNow,
                ConcurrencyVersion = 0
            });
        }
        else
        {
            existingCase.RiskClass = riskClass;
            existingCase.Recommendation = recommendation;
            existingCase.ConcurrencyVersion++;
        }

        await AppendAuditLogAsync(auditEventType, "CreditRequest", requestId, JsonSerializer.Serialize(auditPayload), ct);
        await _dbContext.SaveChangesAsync(ct);
    }

    private async Task AppendCrcConsultAuditLogAsync(CrcConsultationResult result, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            result.RequestId,
            result.HasActiveIncidents,
            result.ActiveContracts,
            result.SourceSystem,
            result.ConsultedAt
        });

        await AppendAuditLogAsync("CRC_CONSULTED", "CreditRequest", result.RequestId, payload, ct);
    }

    private Task AppendAuditLogAsync(
        string eventType,
        string entityType,
        Guid entityId,
        string payload,
        CancellationToken ct) =>
        AuditLogChainHelper.AppendAsync(_dbContext, eventType, entityType, entityId, payload, ct);
}
