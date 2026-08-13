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

        services.Configure<LlmOptions>(configuration.GetSection(LlmOptions.SectionName));
        services.PostConfigure<LlmOptions>(opts => ApplyLlmEnvOverrides(configuration, opts));
        services.Configure<ContextMemoryOptions>(configuration.GetSection(ContextMemoryOptions.SectionName));
        services.Configure<ModelRiskOptions>(configuration.GetSection(ModelRiskOptions.SectionName));
        services.Configure<F1ComplianceOptions>(configuration.GetSection(F1ComplianceOptions.SectionName));
        services.Configure<ModelPromotionThresholds>(configuration.GetSection(ModelPromotionThresholds.SectionName));
        services.Configure<OnnxScoringOptions>(configuration.GetSection(OnnxScoringOptions.SectionName));
        services.Configure<EarlyWarningBatchOptions>(configuration.GetSection(EarlyWarningBatchOptions.SectionName));
        services.AddSingleton<OnnxScoringService>();
        services.AddTransient<ContextMemoryAuthHandler>();
        services.AddHttpClient<INarrativeLlmClient, OpenAiCompatibleNarrativeLlmClient>((sp, client) =>
            {
                var cm = sp.GetRequiredService<IOptions<ContextMemoryOptions>>().Value;
                var llm = sp.GetRequiredService<IOptions<LlmOptions>>().Value;
                var baseUrl = cm.IsConfigured ? cm.BaseUrl : llm.BaseUrl;
                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(120);
            })
            .AddHttpMessageHandler<ContextMemoryAuthHandler>();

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
        services.AddScoped<IDocumentParsingService, LlmDocumentParsingService>();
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

    /// <summary>Overlay <c>LLM_*</c> environment variables onto <see cref="LlmOptions"/>.</summary>
    internal static void ApplyLlmEnvOverrides(IConfiguration configuration, LlmOptions opts)
    {
        void ApplyBool(string key, Action<bool> set)
        {
            var v = configuration[key];
            if (!string.IsNullOrWhiteSpace(v) && bool.TryParse(v, out var b))
                set(b);
        }

        void ApplyString(string key, Action<string> set)
        {
            var v = configuration[key];
            if (!string.IsNullOrWhiteSpace(v))
                set(v);
        }

        ApplyBool("LLM_ENABLED", v => opts.Enabled = v);
        ApplyString("LLM_BASE_URL", v => opts.BaseUrl = v);
        ApplyString("LLM_MODEL", v => opts.Model = v);
    }
}
