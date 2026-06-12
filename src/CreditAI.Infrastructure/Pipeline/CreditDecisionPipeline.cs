using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Integrations;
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
    private readonly ICirbeGateway _cirbeGateway;
    private readonly IberianExpansionOptions _iberianExpansion;
    private readonly IReadOnlyList<IDataProvider> _dataProviders;
    private readonly ICollectionAgentOrchestrator _collectionOrchestrator;
    private readonly CreditAiDbContext _dbContext;
    private readonly IModelRegistryService _modelRegistryService;
    private readonly IAmlScreeningService _amlScreeningService;
    private readonly ISolvencyAssessor _solvencyAssessor;
    private readonly ICreditDecisionPackageService _packageService;
    private readonly IChallengerScoringEngine _challengerScoringEngine;
    private readonly IModelDriftMonitor _modelDriftMonitor;
    private readonly ModelRiskOptions _modelRiskOptions;
    private readonly F1ComplianceOptions _f1Options;
    private readonly IManualDataEntryService _manualDataEntry;

    public CreditDecisionPipeline(
        IScoringEngine scoringEngine,
        INarrativeWriter narrativeWriter,
        ICreditRequestIntakeService creditRequestIntakeService,
        ICrcGateway crcGateway,
        ICirbeGateway cirbeGateway,
        IOptions<IberianExpansionOptions> iberianExpansion,
        IEnumerable<IDataProvider> dataProviders,
        ICollectionAgentOrchestrator collectionOrchestrator,
        CreditAiDbContext dbContext,
        IModelRegistryService modelRegistryService,
        IAmlScreeningService amlScreeningService,
        ISolvencyAssessor solvencyAssessor,
        ICreditDecisionPackageService packageService,
        IChallengerScoringEngine challengerScoringEngine,
        IModelDriftMonitor modelDriftMonitor,
        IOptions<ModelRiskOptions> modelRiskOptions,
        IOptions<F1ComplianceOptions> f1Options,
        IManualDataEntryService manualDataEntry)
    {
        _scoringEngine = scoringEngine;
        _narrativeWriter = narrativeWriter;
        _creditRequestIntakeService = creditRequestIntakeService;
        _crcGateway = crcGateway;
        _cirbeGateway = cirbeGateway;
        _iberianExpansion = iberianExpansion.Value;
        _dataProviders = dataProviders.ToList();
        _collectionOrchestrator = collectionOrchestrator;
        _dbContext = dbContext;
        _modelRegistryService = modelRegistryService;
        _amlScreeningService = amlScreeningService;
        _solvencyAssessor = solvencyAssessor;
        _packageService = packageService;
        _challengerScoringEngine = challengerScoringEngine;
        _modelDriftMonitor = modelDriftMonitor;
        _modelRiskOptions = modelRiskOptions.Value;
        _f1Options = f1Options.Value;
        _manualDataEntry = manualDataEntry;
    }

    public async Task<CreditDecisionSnapshot> BuildDecisionSnapshotAsync(Guid requestId, CancellationToken ct)
    {
        var request = await _creditRequestIntakeService.GetByIdAsync(requestId, ct);
        if (request is null)
            throw new InvalidOperationException("Pedido de credito nao encontrado.");

        await _manualDataEntry.MarkIntakeInProgressAsync(requestId, ct);

        await PipelineStepAuditor.LogStepAsync(_dbContext, "INTAKE", requestId, new
        {
            request.Segment,
            request.ApplicantType,
            request.AmountRequested
        }, ct);
        await _dbContext.SaveChangesAsync(ct);

        var regulatoryResult = await ConsultRegulatoryCreditBureauAsync(request, ct);

        AmlScreeningResult amlResult;
        try
        {
            amlResult = await _amlScreeningService.ScreenAsync(
                new AmlScreeningCommand(
                    requestId,
                    request.ApplicantType.ToString(),
                    request.Segment.ToString(),
                    request.AmountRequested,
                    request.Purpose),
                ct);
        }
        catch (WorldCheckScreeningUnavailableException ex)
        {
            await _manualDataEntry.RecordWorldCheckFailureAsync(requestId, ex.ProviderReference, ct);
            await EnsureManualDataOrThrowAsync(request, ct);
            throw new InvalidOperationException(
                "World-Check indisponivel; dados manuais de triagem AML obrigatorios.",
                ex);
        }

        await PipelineStepAuditor.LogStepAsync(_dbContext, "AML", requestId, new
        {
            amlResult.CaseId,
            amlResult.RiskRating,
            amlResult.SanctionsHit,
            amlResult.PepFlag
        }, ct);
        await _dbContext.SaveChangesAsync(ct);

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

        if (AmlSolvencyCompliancePolicy.RequiresEnhancedDueDiligence(amlResult.PepFlag, amlResult.RiskRating))
        {
            await EscalateToHumanReviewAsync(
                requestId,
                riskClass: amlResult.RiskRating,
                recommendation: "PEP ou risco AML elevado - diligencia reforcada (EDD) obrigatoria",
                auditEventType: "AML_PEP_ENHANCED_DUE_DILIGENCE",
                auditPayload: new
                {
                    requestId,
                    amlResult.CaseId,
                    amlResult.PepFlag,
                    amlResult.RiskRating
                },
                ct);
        }

        decimal? openBankingMonthlyIncome = null;
        var openBankingUsed = false;
        double? openBankingStabilityIndex = null;
        var subjectRef = !string.IsNullOrWhiteSpace(request.SubjectTaxId)
            ? request.SubjectTaxId
            : requestId.ToString("N");
        var providerFetchCommand = new DataProviderFetchCommand(
            requestId,
            subjectRef,
            request.Segment.ToString(),
            request.ApplicantType.ToString(),
            request.Purpose);

        var providerMetricsBySource = new Dictionary<string, IReadOnlyDictionary<string, double>>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var provider in _dataProviders)
        {
            if (!provider.SupportedSegments.Contains(request.Segment.ToString(), StringComparer.OrdinalIgnoreCase))
                continue;

            var fetch = await provider.FetchAsync(providerFetchCommand, ct);
            var sourceKey = ManualDataEntryPolicy.NormalizeSourceKey(fetch.ProviderName);
            await _manualDataEntry.RecordProviderFetchOutcomeAsync(
                requestId,
                sourceKey,
                fetch.Success,
                fetch.FailureReason,
                fetch.Metrics,
                ct);

            var gapReason = ManualDataEntryPolicy.ClassifyProviderFetch(fetch.Success, fetch.Metrics, sourceKey);
            IReadOnlyDictionary<string, double> effectiveMetrics;
            var usedManual = false;
            if (gapReason is null)
            {
                effectiveMetrics = fetch.Metrics;
            }
            else
            {
                var manualMetrics = await _manualDataEntry.TryGetManualMetricsAsync(requestId, sourceKey, ct);
                if (manualMetrics is null)
                {
                    await AppendAuditLogAsync(
                        "PROVIDER_FETCHED",
                        "CreditRequest",
                        requestId,
                        JsonSerializer.Serialize(new
                        {
                            requestId,
                            fetch.ProviderName,
                            sourceKey,
                            fetch.Success,
                            fetch.FailureReason,
                            gapReason,
                            requiresManualEntry = true,
                            fetch.FetchedAt
                        }),
                        ct);
                    continue;
                }

                effectiveMetrics = manualMetrics;
                usedManual = true;
            }

            providerMetricsBySource[sourceKey] = effectiveMetrics;

            if (sourceKey == ManualDataSources.Yapily)
            {
                openBankingUsed = true;
                if (effectiveMetrics.TryGetValue("monthly_net_income", out var monthly))
                    openBankingMonthlyIncome = (decimal)monthly;
                if (effectiveMetrics.TryGetValue("income_stability_index", out var stability))
                    openBankingStabilityIndex = stability;
            }

            await AppendAuditLogAsync(
                "PROVIDER_FETCHED",
                "CreditRequest",
                requestId,
                JsonSerializer.Serialize(new
                {
                    requestId,
                    fetch.ProviderName,
                    sourceKey,
                    fetch.Success,
                    fetch.FailureReason,
                    usedManual,
                    fetch.FetchedAt
                }),
                ct);
        }

        await EnsureManualDataOrThrowAsync(request, ct);

        await _dbContext.SaveChangesAsync(ct);

        var collectionContext = new CollectionContext(
            requestId,
            request.Segment.ToString(),
            request.ApplicantType.ToString(),
            request.AmountRequested,
            request.TermMonths,
            request.Purpose,
            regulatoryResult,
            providerMetricsBySource);

        var agentCollection = await _collectionOrchestrator.CollectAllAsync(collectionContext, ct);
        await PipelineStepAuditor.LogStepAsync(_dbContext, "COLLECT", requestId, new
        {
            Agents = agentCollection.Agents.Select(a => a.AgentName).ToArray(),
            agentCollection.AggregateDataQuality,
            FieldCount = agentCollection.MergedFields.Count,
            ProviderSources = providerMetricsBySource.Keys.ToArray()
        }, ct);
        await _dbContext.SaveChangesAsync(ct);

        var normalizedAmount = Math.Clamp((double)(request.AmountRequested / 200000m), 0.05, 0.95);
        var normalizedTerm = Math.Clamp(request.TermMonths / 120.0, 0.1, 0.95);
        var segmentShift = request.Segment switch
        {
            ApplicantSegment.Consumer => 0.02,
            ApplicantSegment.Sme => 0.06,
            ApplicantSegment.Corporate => 0.09,
            _ => 0.04
        };

        var crcIncidentFactor = regulatoryResult.HasActiveIncidents ? 1 : 0;
        var externalIncidents = Math.Max(crcIncidentFactor, regulatoryResult.ActiveContracts >= 3 ? 2 : 1);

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

        ApplyAgentFields(agentCollection.MergedFields, featureValues, request.Segment);

        foreach (var (sourceKey, metrics) in providerMetricsBySource)
            ProviderMetricsFeatureMapper.Apply(sourceKey, metrics, featureValues, request.Segment);

        await PipelineStepAuditor.LogStepAsync(_dbContext, "FEATURES", requestId, new
        {
            Features = featureValues.Keys.ToArray(),
            agentCollection.AggregateDataQuality
        }, ct);
        await _dbContext.SaveChangesAsync(ct);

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

        await PipelineStepAuditor.LogStepAsync(_dbContext, "SCORE", requestId, new
        {
            score.ScorePoints,
            score.Pd12m,
            RiskClass = score.RiskClass.ToString(),
            outputModelVersion
        }, ct);
        await _dbContext.SaveChangesAsync(ct);

        await EnsureConsumerHumanReviewEscalationAsync(
            request,
            score,
            aiRecommendation: null,
            ct);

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
                regulatoryResult.ActiveContracts,
                regulatoryResult.HasActiveIncidents,
                openBankingMonthlyIncome,
                openBankingUsed),
            ct);

        await PipelineStepAuditor.LogStepAsync(_dbContext, "SOLVENCY", requestId, new
        {
            solvency.Dsti,
            solvency.Lti,
            solvency.StressPass,
            solvency.RequiresHumanReview
        }, ct);
        await _dbContext.SaveChangesAsync(ct);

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

        await PipelineStepAuditor.LogStepAsync(_dbContext, "PROPOSAL", requestId, new
        {
            proposal.SuggestedLimit,
            proposal.TermMonths,
            proposal.RateSpreadBps,
            proposal.DecisionRecommendation
        }, ct);
        await _dbContext.SaveChangesAsync(ct);

        await EnsureConsumerHumanReviewEscalationAsync(
            request,
            score,
            proposal.DecisionRecommendation,
            ct);

        var narrativeResult = await _narrativeWriter.WriteDossierAsync(score, proposal, ct);
        var aiRecommendation = proposal.DecisionRecommendation;
        var persistableNarrative = NarrativeCompliancePolicy.PersistableNarrativeText(
            narrativeResult.Narrative,
            narrativeResult.IsGrounded);

        await PipelineStepAuditor.LogStepAsync(_dbContext, "NARRATIVE", requestId, new
        {
            narrativeResult.IsGrounded,
            narrativeResult.LlmModelVersion,
            HasText = !string.IsNullOrWhiteSpace(persistableNarrative)
        }, ct);

        if (!narrativeResult.IsGrounded)
        {
            await AuditLogChainHelper.AppendAsync(
                _dbContext,
                "NARRATIVE_GROUNDING_FAILED",
                "CreditRequest",
                requestId,
                JsonSerializer.Serialize(new
                {
                    requestId,
                    narrativeResult.LlmModelVersion,
                    outputModelVersion
                }),
                ct);
        }

        await _dbContext.SaveChangesAsync(ct);

        await PipelineStepAuditor.LogStepAsync(_dbContext, "PACKAGE", requestId, new { aiRecommendation }, ct);
        await _dbContext.SaveChangesAsync(ct);

        var persisted = await _packageService.PersistScoreAndProposalAsync(
            new PersistCreditPackageCommand(
                requestId,
                score,
                outputModelVersion,
                proposal,
                persistableNarrative,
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
            persistableNarrative,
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

    private static void ApplyAgentFields(
        IReadOnlyDictionary<string, double> merged,
        Dictionary<string, double> featureValues,
        ApplicantSegment segment)
    {
        if (merged.TryGetValue("income_stability_index", out var agentIncome)
            && featureValues.TryGetValue("income_stability", out var currentIncome))
            featureValues["income_stability"] = Math.Clamp((currentIncome + agentIncome) / 2.0, 0.35, 0.95);

        if (merged.TryGetValue("behavioral_incident_score", out var behavioral)
            && behavioral < 0.5)
            featureValues["external_incidents_12m"] = Math.Max(featureValues["external_incidents_12m"], 2);

        if (segment is ApplicantSegment.Sme or ApplicantSegment.Corporate
            && merged.TryGetValue("sector_stress_index", out var sectorStress))
            featureValues["sector_risk"] = Math.Clamp(sectorStress, 0.15, 0.9);

        if (segment is ApplicantSegment.Sme or ApplicantSegment.Corporate
            && merged.TryGetValue("group_complexity_index", out var complexity))
            featureValues["leverage_ratio"] = Math.Clamp(
                featureValues.GetValueOrDefault("leverage_ratio", 0.4) + complexity * 0.1,
                0.15,
                0.95);
    }

    private static string ResolveRecommendation(ScoreResult score, SolvencyAssessmentResult solvency)
    {
        if (score.RiskClass is RiskClass.VeryHigh)
            return "CONDITIONAL";

        if (!solvency.StressPass)
            return "CONDITIONAL";

        return "APPROVED";
    }

    private async Task EnsureConsumerHumanReviewEscalationAsync(
        CreditRequestDto request,
        ScoreResult score,
        string? aiRecommendation,
        CancellationToken ct)
    {
        if (!ConsumerCreditF1Policy.RequiresMandatoryHumanReview(
                request.ApplicantType,
                request.Segment,
                aiRecommendation,
                score.Pd12m,
                score.RiskClass.ToString(),
                _f1Options.MaxPd12mConsumer))
        {
            return;
        }

        var auditType = aiRecommendation is not null
            ? "CONSUMER_ADVERSE_RECOMMENDATION"
            : "CONSUMER_PD_OR_RISK_ESCALATION";

        await EscalateToHumanReviewAsync(
            request.Id,
            score.RiskClass.ToString().ToUpperInvariant(),
            aiRecommendation ?? "Revisao humana obrigatoria (Art. 22 RGPD)",
            auditType,
            new
            {
                request.Id,
                score.Pd12m,
                RiskClass = score.RiskClass.ToString(),
                aiRecommendation,
                maxPd12m = _f1Options.MaxPd12mConsumer
            },
            ct,
            score.ScorePoints);
    }

    private async Task EnsureManualDataOrThrowAsync(CreditRequestDto request, CancellationToken ct)
    {
        if (!await _manualDataEntry.HasUnresolvedGapsAsync(request.Id, request.Segment, ct))
            return;

        await _manualDataEntry.MarkAwaitingManualDataAsync(request.Id, ct);
        await _dbContext.SaveChangesAsync(ct);

        var pending = await _manualDataEntry.GetPendingSourceKeysAsync(request.Id, request.Segment, ct);
        throw new ManualDataRequiredException(request.Id, pending);
    }

    private async Task EscalateToHumanReviewAsync(
        Guid requestId,
        string riskClass,
        string recommendation,
        string auditEventType,
        object auditPayload,
        CancellationToken ct,
        int scorePoints = 0)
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
                ScorePoints = scorePoints,
                RiskClass = riskClass,
                Recommendation = recommendation,
                Reviewer = "system@creditai.local",
                CreatedAt = DateTimeOffset.UtcNow,
                ConcurrencyVersion = 0
            });
        }
        else
        {
            if (scorePoints > 0)
                existingCase.ScorePoints = scorePoints;
            existingCase.RiskClass = riskClass;
            existingCase.Recommendation = recommendation;
            existingCase.ConcurrencyVersion++;
        }

        await AppendAuditLogAsync(auditEventType, "CreditRequest", requestId, JsonSerializer.Serialize(auditPayload), ct);
        await _dbContext.SaveChangesAsync(ct);
    }

    private async Task<CrcConsultationResult> ConsultRegulatoryCreditBureauAsync(
        CreditRequestDto request,
        CancellationToken ct)
    {
        if (request.ApplicantMarket == ApplicantMarket.Spain)
        {
            if (!_iberianExpansion.EnableSpainExpansion)
            {
                throw new InvalidOperationException(
                    "Pedido com mercado ES requer Integrations:IberianExpansion:EnableSpainExpansion=true.");
            }

            return await ConsultCirbeAsync(request.Id, ct);
        }

        return await ConsultCrcAsync(request.Id, ct);
    }

    private async Task<CrcConsultationResult> ConsultCrcAsync(Guid requestId, CancellationToken ct)
    {
        try
        {
            var crcResult = await _crcGateway.ConsultAsync(requestId, ct);
            await _manualDataEntry.RecordProviderFetchOutcomeAsync(
                requestId,
                ManualDataSources.Crc,
                apiSuccess: true,
                failureReason: null,
                new Dictionary<string, double>
                {
                    ["has_active_incidents"] = crcResult.HasActiveIncidents ? 1 : 0,
                    ["active_contracts"] = crcResult.ActiveContracts
                },
                ct);
            await AppendRegulatoryConsultAuditLogAsync(crcResult, "CRC_CONSULTED", ct);
            await _dbContext.SaveChangesAsync(ct);
            return crcResult;
        }
        catch (CrcConsultationUnavailableException ex)
        {
            await _manualDataEntry.RecordCrcFailureAsync(requestId, ex.Message, ct);
            var manual = await _manualDataEntry.TryGetManualCrcAsync(requestId, ct);
            if (manual is null)
            {
                var request = await _creditRequestIntakeService.GetByIdAsync(requestId, ct)
                    ?? throw new InvalidOperationException("Pedido de credito nao encontrado.");
                await EnsureManualDataOrThrowAsync(request, ct);
                throw new InvalidOperationException(
                    "Fonte regulatoria CRC indisponivel; dados manuais obrigatorios.",
                    ex);
            }

            await AppendRegulatoryConsultAuditLogAsync(manual, "CRC_CONSULTED", ct);
            await _dbContext.SaveChangesAsync(ct);
            return manual;
        }
    }

    private async Task<CrcConsultationResult> ConsultCirbeAsync(Guid requestId, CancellationToken ct)
    {
        try
        {
            var cirbe = await _cirbeGateway.ConsultAsync(requestId, ct);
            var mapped = new CrcConsultationResult(
                cirbe.RequestId,
                cirbe.HasActiveIncidents,
                cirbe.ActiveContracts,
                cirbe.ConsultedAt,
                cirbe.SourceSystem);

            await _manualDataEntry.RecordProviderFetchOutcomeAsync(
                requestId,
                ManualDataSources.Cirbe,
                apiSuccess: true,
                failureReason: null,
                new Dictionary<string, double>
                {
                    ["has_active_incidents"] = mapped.HasActiveIncidents ? 1 : 0,
                    ["active_contracts"] = mapped.ActiveContracts
                },
                ct);
            await AppendRegulatoryConsultAuditLogAsync(mapped, "CIRBE_CONSULTED", ct);
            await _dbContext.SaveChangesAsync(ct);
            return mapped;
        }
        catch (CirbeConsultationUnavailableException ex)
        {
            await _manualDataEntry.RecordCirbeFailureAsync(requestId, ex.Message, ct);
            var manual = await _manualDataEntry.TryGetManualCirbeAsync(requestId, ct);
            if (manual is null)
            {
                var request = await _creditRequestIntakeService.GetByIdAsync(requestId, ct)
                    ?? throw new InvalidOperationException("Pedido de credito nao encontrado.");
                await EnsureManualDataOrThrowAsync(request, ct);
                throw new InvalidOperationException(
                    "Fonte regulatoria CIRBE indisponivel; dados manuais obrigatorios.",
                    ex);
            }

            await AppendRegulatoryConsultAuditLogAsync(manual, "CIRBE_CONSULTED", ct);
            await _dbContext.SaveChangesAsync(ct);
            return manual;
        }
    }

    private async Task AppendRegulatoryConsultAuditLogAsync(
        CrcConsultationResult result,
        string eventType,
        CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            result.RequestId,
            result.HasActiveIncidents,
            result.ActiveContracts,
            result.SourceSystem,
            result.ConsultedAt
        });

        await AppendAuditLogAsync(eventType, "CreditRequest", result.RequestId, payload, ct);
    }

    private Task AppendAuditLogAsync(
        string eventType,
        string entityType,
        Guid entityId,
        string payload,
        CancellationToken ct) =>
        AuditLogChainHelper.AppendAsync(_dbContext, eventType, entityType, entityId, payload, ct);
}
