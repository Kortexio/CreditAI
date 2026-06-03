using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.ModelRegistry;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.ModelRisk;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

internal static class ModelRegistryTestHelper
{
    public static ModelMetricsDto CompliantMetrics => new(0.78, 0.56, 0.32, 0.12, 0.08);

    public static RegisterModelDraftCommand CompliantDraftCommand(
        ApplicantSegment segment,
        string modelVersion) =>
        new(
            segment,
            modelVersion,
            "Validacao independente concluida",
            "modelrisk@creditai.local",
            $"repo://ml/model_cards/{modelVersion}.md",
            CompliantMetrics,
            FairnessPassed: true,
            IndependentValidatedBy: "validator@creditai.local");

    public static (ModelRegistryService Registry, ModelBacktestingService Backtesting) CreateServices(CreditAiDbContext db)
    {
        var thresholds = Options.Create(new ModelPromotionThresholds());
        var env = new TestHostEnvironment();
        var gate = new ModelPromotionGate(thresholds, new ModelCardValidator(env));
        return (new ModelRegistryService(db, gate), new ModelBacktestingService(db, thresholds));
    }

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "CreditAI.Tests";
        public string ContentRootPath { get; set; } = FindRepoRoot() ?? Directory.GetCurrentDirectory();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

        private static string? FindRepoRoot()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir is not null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "CreditAI.sln")))
                    return dir.FullName;
                dir = dir.Parent;
            }

            return null;
        }
    }

    public static async Task<ModelRegistryEntryDto> RegisterValidatedAndReadyAsync(
        CreditAiDbContext db,
        ApplicantSegment segment,
        string modelVersion,
        CancellationToken ct)
    {
        var (registry, backtesting) = CreateServices(db);
        var draft = await registry.RegisterDraftAsync(CompliantDraftCommand(segment, modelVersion), ct);
        await backtesting.RunBacktestAsync(new RunModelBacktestCommand(draft.Id, "modelrisk@creditai.local"), ct);
        return draft;
    }

    public static async Task RegisterAllSegmentsApprovedAsync(CreditAiDbContext db, CancellationToken ct)
    {
        await RegisterValidatedAndReadyAsync(db, ApplicantSegment.Consumer, SegmentModelVersions.ConsumerProduction, ct);
        await RegisterValidatedAndReadyAsync(db, ApplicantSegment.Sme, SegmentModelVersions.SmeProduction, ct);
        await RegisterValidatedAndReadyAsync(db, ApplicantSegment.Corporate, SegmentModelVersions.CorporateProduction, ct);

        var (registry, _) = CreateServices(db);
        foreach (var (segment, version) in new[]
                 {
                     (ApplicantSegment.Consumer, SegmentModelVersions.ConsumerProduction),
                     (ApplicantSegment.Sme, SegmentModelVersions.SmeProduction),
                     (ApplicantSegment.Corporate, SegmentModelVersions.CorporateProduction)
                 })
        {
            var draft = await db.ModelRegistryEntries.FirstAsync(x => x.ModelVersion == version, ct);
            await registry.ApproveAsync(
                new ApproveModelCommand(draft.Id, "supervisor@creditai.local", "aprovacao teste multi-segmento"),
                ct);
        }
    }
}
