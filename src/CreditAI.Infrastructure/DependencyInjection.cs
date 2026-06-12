using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Infrastructure.Agents;
using CreditAI.Infrastructure.Aml;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.DocumentProcessing;
using CreditAI.Infrastructure.HumanReview;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.ModelRegistry;
using CreditAI.Infrastructure.ModelRisk;
using CreditAI.Infrastructure.Monitoring;
using CreditAI.Infrastructure.Narrative;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Pipeline;
using CreditAI.Infrastructure.Integrations;
using CreditAI.Infrastructure.Providers;
using CreditAI.Infrastructure.Regulatory;
using CreditAI.Infrastructure.Scoring;
using CreditAI.Infrastructure.Ops;
using CreditAI.Infrastructure.Solvency;
using CreditAI.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCreditAiInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCreditAiIntegrations(configuration);
        services.Configure<IberianExpansionOptions>(configuration.GetSection(IberianExpansionOptions.SectionName));
        services.AddCreditAiDbContext(configuration);

        services.Configure<OllamaOptions>(configuration.GetSection(OllamaOptions.SectionName));
        services.Configure<ModelRiskOptions>(configuration.GetSection(ModelRiskOptions.SectionName));
        services.Configure<F1ComplianceOptions>(configuration.GetSection(F1ComplianceOptions.SectionName));
        services.Configure<ModelPromotionThresholds>(configuration.GetSection(ModelPromotionThresholds.SectionName));
        services.Configure<OnnxScoringOptions>(configuration.GetSection(OnnxScoringOptions.SectionName));
        services.Configure<EarlyWarningBatchOptions>(configuration.GetSection(EarlyWarningBatchOptions.SectionName));
        services.AddSingleton<OnnxScoringService>();
        services.AddHttpClient<INarrativeLlmClient, OllamaNarrativeLlmClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(120);
        });

        services.AddScoped<IScoringEngine, SegmentAwareScoringEngine>();
        services.AddScoped<IChallengerScoringEngine, SegmentAwareChallengerScoringEngine>();
        services.AddHostedService<DevelopmentModelRegistrySeeder>();
        services.AddHostedService<EarlyWarningBatchHostedService>();
        services.AddScoped<IModelDriftMonitor, ModelDriftMonitorService>();
        services.AddScoped<INarrativeGroundingChecker, NumericNarrativeGroundingChecker>();
        services.AddScoped<INarrativeWriter, GuardedNarrativeWriter>();

        services.AddScoped<ICollectionAgent, BehavioralCollectionAgent>();
        services.AddScoped<ICollectionAgent, FinancialCollectionAgent>();
        services.AddScoped<ICollectionAgent, LegalStructureCollectionAgent>();
        services.AddScoped<ICollectionAgent, SectorMacroCollectionAgent>();
        services.AddScoped<ICollectionAgent, SanctionsAmlCollectionAgent>();
        services.AddScoped<ICollectionAgent, IncomeCollectionAgent>();
        services.AddScoped<ICollectionAgentOrchestrator, CollectionAgentOrchestrator>();
        services.AddScoped<ICrcMonthlyReportService, CrcMonthlyReportService>();
        services.AddScoped<IEarlyWarningMonitorService, PostConcessionMonitoringService>();
        services.AddScoped<IEarlyWarningBatchRunner, EarlyWarningBatchRunner>();
        services.AddScoped<ISupervisorExportService, SupervisorExportService>();
        services.AddScoped<ICirbeExportService, CirbeExportService>();
        services.AddScoped<IOperationalHealthService, OperationalHealthService>();
        services.AddScoped<IRiskDashboardService, RiskDashboardService>();
        services.AddScoped<IModelCardValidator, ModelCardValidator>();
        services.AddScoped<ModelPromotionGate>();
        services.AddScoped<IModelRegistryService, ModelRegistryService>();
        services.AddScoped<IModelBacktestingService, ModelBacktestingService>();
        services.AddScoped<IApplicantExplanationService, ApplicantExplanationService>();
        services.AddScoped<ICreditDecisionPackageService, CreditDecisionPackageService>();
        services.AddScoped<ICreditDossierService, CreditDossierService>();
        services.AddScoped<IUifGoAmlExportService, UifGoAmlExportService>();
        services.AddScoped<IManualDataEntryService, ManualData.ManualDataEntryService>();
        services.AddScoped<IAmlScreeningService, AmlScreeningService>();
        services.AddScoped<ISolvencyAssessor, DeterministicSolvencyAssessor>();
        services.AddScoped<ICreditDecisionPipeline, CreditDecisionPipeline>();
        services.AddScoped<ICreditRequestIntakeService, CreditRequestIntakeService>();
        services.AddScoped<IHumanReviewService, HumanReviewService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        
        // OCR e Document Parsing
        var tessDataPath = ResolveTessDataPath();
        services.AddScoped<IDocumentOcrService>(_ => new TesseractOcrService(tessDataPath));
        services.AddScoped<IDocumentParsingService, OllamaDocumentParsingService>();
        services.AddScoped<IDocumentExtractionService, DocumentExtractionService>();
        
        return services;
    }

    private static string ResolveTessDataPath()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "tessdata"),
            Path.Combine(Directory.GetCurrentDirectory(), "tessdata"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "tessdata")),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "tessdata"))
        };

        foreach (var path in candidates)
        {
            if (Directory.Exists(path) && File.Exists(Path.Combine(path, "por.traineddata")))
                return path;
        }

        return "tessdata";
    }
}
