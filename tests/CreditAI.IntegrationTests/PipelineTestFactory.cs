using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Infrastructure.Agents;
using CreditAI.Infrastructure.Aml;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.HumanReview;
using CreditAI.Infrastructure.ManualData;
using CreditAI.Infrastructure.ModelRisk;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Pipeline;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Providers;
using CreditAI.Infrastructure.Scoring;
using Microsoft.Extensions.Logging.Abstractions;
using CreditAI.Infrastructure.Solvency;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

internal static class PipelineTestFactory
{
    private static IOptions<ModelRiskOptions> DefaultModelRiskOptions =>
        Options.Create(new ModelRiskOptions
        {
            PsiAlertThreshold = 0.25,
            PdDivergenceThreshold = 0.05,
            RollingWindowSize = 20,
            MinObservationsForPsi = 5
        });

    private static IOptions<F1ComplianceOptions> DefaultF1Options =>
        Options.Create(new F1ComplianceOptions());

    private static IOptions<IberianExpansionOptions> DefaultIberianOptions =>
        Options.Create(new IberianExpansionOptions { EnableSpainExpansion = true });

    public static CreditDecisionPipeline Create(
        CreditAiDbContext db,
        ICreditRequestIntakeService intake,
        ICrcGateway? crcGateway = null,
        IModelRegistryService? modelRegistry = null,
        IOptions<ModelRiskOptions>? modelRiskOptions = null,
        IOptions<F1ComplianceOptions>? f1Options = null,
        IOptions<IberianExpansionOptions>? iberianOptions = null)
    {
        var manualData = new ManualDataEntryService(db);
        return new CreditDecisionPipeline(
            new SegmentAwareScoringEngine(CreateOnnxScoring()),
            NarrativeTestFactory.CreateWriter(),
            intake,
            crcGateway ?? new NonFailingCrcGateway(),
            new StubCirbeGateway(),
            iberianOptions ?? DefaultIberianOptions,
            CreateTestDataProviders(),
            CreateCollectionOrchestrator(),
            db,
            modelRegistry ?? ModelRegistryTestFactory.CreateService("consumer-v1.0.0"),
            new AmlScreeningService(db, new CreditAI.Infrastructure.Aml.StubWorldCheckScreeningClient(), manualData),
            new DeterministicSolvencyAssessor(db),
            new CreditDecisionPackageService(db),
            new SegmentAwareChallengerScoringEngine(),
            new ModelDriftMonitorService(db, modelRiskOptions ?? DefaultModelRiskOptions),
            modelRiskOptions ?? DefaultModelRiskOptions,
            f1Options ?? DefaultF1Options,
            manualData);
    }

    public static HumanReviewService CreateHumanReviewService(
        CreditAiDbContext db,
        ICreditDecisionPipeline? pipeline = null)
    {
        var intake = new CreditRequestIntakeService(db);
        pipeline ??= Create(db, intake);
        return new HumanReviewService(db, pipeline, intake, new CreditDecisionPackageService(db));
    }

    private static CollectionAgentOrchestrator CreateCollectionOrchestrator() =>
        new([
            new BehavioralCollectionAgent(),
            new FinancialCollectionAgent(),
            new SanctionsAmlCollectionAgent(),
            new IncomeCollectionAgent()
        ]);

    internal static OnnxScoringService CreateOnnxScoring() =>
        new(Options.Create(new OnnxScoringOptions()), NullLogger<OnnxScoringService>.Instance);

    private static IDataProvider[] CreateTestDataProviders() =>
    [
        new StubOpenBankingProvider(),
        new StubOrbisProvider(),
        new StubSabiProvider(),
        new StubIesProvider(),
        new StubCreditsafeProvider(),
        new StubMoodysEdfProvider(),
        new StubEsgRatingsProvider()
    ];

    internal sealed class NonFailingCrcGateway : ICrcGateway
    {
        public Task<CrcConsultationResult> ConsultAsync(Guid requestId, CancellationToken ct) =>
            Task.FromResult(new CrcConsultationResult(
                requestId,
                HasActiveIncidents: false,
                ActiveContracts: 1,
                ConsultedAt: DateTimeOffset.UtcNow,
                SourceSystem: "CRC-TEST"));

        public Task<CrcMonthlyReportResult> SubmitMonthlyReportAsync(CrcMonthlyReportCommand command, CancellationToken ct) =>
            Task.FromResult(new CrcMonthlyReportResult("ref", DateTimeOffset.UtcNow, command.Entries.Count));

        public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct) =>
            Task.FromResult(new ProviderHealthDto("CRC-TEST", true, true, 1, null));
    }
}
