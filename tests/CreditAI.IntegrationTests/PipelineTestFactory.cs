using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Aml;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.HumanReview;
using CreditAI.Infrastructure.ModelRisk;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Pipeline;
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

    public static CreditDecisionPipeline Create(
        CreditAiDbContext db,
        ICreditRequestIntakeService intake,
        ICrcGateway? crcGateway = null,
        IModelRegistryService? modelRegistry = null,
        IOptions<ModelRiskOptions>? modelRiskOptions = null) =>
        new(
            new SegmentAwareScoringEngine(CreateOnnxScoring()),
            NarrativeTestFactory.CreateWriter(),
            intake,
            crcGateway ?? new NonFailingCrcGateway(),
            [new StubOpenBankingProvider()],
            db,
            modelRegistry ?? ModelRegistryTestFactory.CreateService("consumer-v1.0.0"),
            new AmlScreeningService(db),
            new DeterministicSolvencyAssessor(db),
            new CreditDecisionPackageService(db),
            new SegmentAwareChallengerScoringEngine(),
            new ModelDriftMonitorService(db, modelRiskOptions ?? DefaultModelRiskOptions),
            modelRiskOptions ?? DefaultModelRiskOptions);

    public static HumanReviewService CreateHumanReviewService(
        CreditAiDbContext db,
        ICreditDecisionPipeline? pipeline = null)
    {
        var intake = new CreditRequestIntakeService(db);
        pipeline ??= Create(db, intake);
        return new HumanReviewService(db, pipeline, intake, new CreditDecisionPackageService(db));
    }

    internal static OnnxScoringService CreateOnnxScoring() =>
        new(Options.Create(new OnnxScoringOptions()), NullLogger<OnnxScoringService>.Instance);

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
