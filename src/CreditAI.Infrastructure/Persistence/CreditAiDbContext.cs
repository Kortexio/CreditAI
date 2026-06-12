using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Persistence;

public sealed class CreditAiDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public CreditAiDbContext(DbContextOptions<CreditAiDbContext> options)
        : this(options, NullTenantContext.Instance)
    {
    }

    public CreditAiDbContext(DbContextOptions<CreditAiDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<HumanReviewCaseEntity> HumanReviewCases => Set<HumanReviewCaseEntity>();
    public DbSet<HumanReviewDecisionEntity> HumanReviewDecisions => Set<HumanReviewDecisionEntity>();
    public DbSet<AuditLogEntity> AuditLogs => Set<AuditLogEntity>();
    public DbSet<CreditRequestEntity> CreditRequests => Set<CreditRequestEntity>();
    public DbSet<HumanReviewBatchOperationEntity> HumanReviewBatchOperations => Set<HumanReviewBatchOperationEntity>();
    public DbSet<ModelRegistryEntryEntity> ModelRegistryEntries => Set<ModelRegistryEntryEntity>();
    public DbSet<AmlCaseEntity> AmlCases => Set<AmlCaseEntity>();
    public DbSet<SolvencyAssessmentEntity> SolvencyAssessments => Set<SolvencyAssessmentEntity>();
    public DbSet<CreditScoreEntity> CreditScores => Set<CreditScoreEntity>();
    public DbSet<CreditProposalEntity> CreditProposals => Set<CreditProposalEntity>();
    public DbSet<CreditDecisionEntity> CreditDecisions => Set<CreditDecisionEntity>();
    public DbSet<ApplicantExplanationEntity> ApplicantExplanations => Set<ApplicantExplanationEntity>();
    public DbSet<ModelScoreObservationEntity> ModelScoreObservations => Set<ModelScoreObservationEntity>();
    public DbSet<ModelDriftBaselineEntity> ModelDriftBaselines => Set<ModelDriftBaselineEntity>();
    public DbSet<ModelDriftAlertEntity> ModelDriftAlerts => Set<ModelDriftAlertEntity>();
    public DbSet<ModelBacktestReportEntity> ModelBacktestReports => Set<ModelBacktestReportEntity>();
    public DbSet<EarlyWarningSignalEntity> EarlyWarningSignals => Set<EarlyWarningSignalEntity>();
    public DbSet<WatchlistEntryEntity> WatchlistEntries => Set<WatchlistEntryEntity>();
    public DbSet<ProviderIntegrationOutcomeEntity> ProviderIntegrationOutcomes => Set<ProviderIntegrationOutcomeEntity>();
    public DbSet<ManualProviderDataEntity> ManualProviderData => Set<ManualProviderDataEntity>();
    public DbSet<DocumentExtractionEntity> DocumentExtractions => Set<DocumentExtractionEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        if (_tenantContext.IsFilterEnabled)
        {
            modelBuilder.Entity<CreditRequestEntity>()
                .HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);
        }

        modelBuilder.Entity<HumanReviewCaseEntity>(entity =>
        {
            entity.ToTable("human_review_cases");
            entity.HasKey(x => x.RequestId);
            entity.Property(x => x.RiskClass).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Recommendation).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Reviewer).HasMaxLength(120).IsRequired();
            entity.Property(x => x.ConcurrencyVersion).IsConcurrencyToken().HasDefaultValue(0L);
        });

        modelBuilder.Entity<HumanReviewDecisionEntity>(entity =>
        {
            entity.ToTable("human_review_decisions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Reviewer).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Decision).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Justification).HasMaxLength(500).IsRequired();
            entity.Property(x => x.BatchId);
            entity.HasIndex(x => x.RequestId);
            entity.HasIndex(x => x.BatchId);
        });

        modelBuilder.Entity<HumanReviewBatchOperationEntity>(entity =>
        {
            entity.ToTable("human_review_batch_operations");
            entity.HasKey(x => x.BatchId);
            entity.Property(x => x.Decision).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Justification).HasMaxLength(500).IsRequired();
            entity.Property(x => x.RequestIdsJson).HasColumnType("jsonb").IsRequired();
        });

        modelBuilder.Entity<AuditLogEntity>(entity =>
        {
            entity.ToTable("audit_log");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.EventType).HasMaxLength(80).IsRequired();
            entity.Property(x => x.EntityType).HasMaxLength(50).IsRequired();
            entity.Property(x => x.PayloadJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.PrevHash).HasMaxLength(64);
            entity.Property(x => x.RowHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => x.EventAt);
        });

        modelBuilder.Entity<CreditRequestEntity>(entity =>
        {
            entity.ToTable("credit_requests");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ApplicantType).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Segment).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Purpose).HasMaxLength(250).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ApplicantMarket).HasMaxLength(5).IsRequired();
            entity.Property(x => x.SubjectTaxId).HasMaxLength(20);
            entity.Property(x => x.ConsentsJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.ConcurrencyVersion).IsConcurrencyToken().HasDefaultValue(0L);
            entity.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<ModelRegistryEntryEntity>(entity =>
        {
            entity.ToTable("model_registry_entries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Segment).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ModelVersion).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ValidationSummary).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.ApprovalNotes).HasMaxLength(2000);
            entity.Property(x => x.CreatedBy).HasMaxLength(120).IsRequired();
            entity.Property(x => x.ApprovedBy).HasMaxLength(120);
            entity.Property(x => x.ModelCardUri).HasMaxLength(500);
            entity.Property(x => x.MetricsJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.IndependentValidatedBy).HasMaxLength(120);
            entity.HasIndex(x => new { x.Segment, x.ModelVersion }).IsUnique();
            entity.HasIndex(x => new { x.Segment, x.Status });
            entity.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<ModelBacktestReportEntity>(entity =>
        {
            entity.ToTable("model_backtest_reports");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Segment).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ModelVersion).HasMaxLength(80).IsRequired();
            entity.Property(x => x.RunBy).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => x.ModelRegistryId);
            entity.HasIndex(x => x.RunAt);
        });

        modelBuilder.Entity<AmlCaseEntity>(entity =>
        {
            entity.ToTable("aml_cases");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RiskRating).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ScreeningRefsJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.UifReportRef).HasMaxLength(64);
            entity.HasIndex(x => x.RequestId);
            entity.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<SolvencyAssessmentEntity>(entity =>
        {
            entity.ToTable("solvency_assessments");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MethodNotes).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => x.RequestId);
            entity.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<CreditScoreEntity>(entity =>
        {
            entity.ToTable("credit_scores");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.RiskClass).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ModelVersion).HasMaxLength(80).IsRequired();
            entity.Property(x => x.FeatureSnapshotHash).HasMaxLength(64).IsRequired();
            entity.Property(x => x.ReasonCodesJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.ShapValuesJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.ChallengerVersion).HasMaxLength(80);
            entity.HasIndex(x => x.RequestId);
            entity.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<CreditProposalEntity>(entity =>
        {
            entity.ToTable("credit_proposals");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.GuaranteesJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.CovenantsJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.AiRecommendation).HasMaxLength(20).IsRequired();
            entity.Property(x => x.LlmModelVersion).HasMaxLength(60);
            entity.HasOne(x => x.Score)
                .WithMany()
                .HasForeignKey(x => x.ScoreId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.RequestId);
            entity.HasIndex(x => x.ScoreId);
            entity.HasIndex(x => x.GeneratedAt);
        });

        modelBuilder.Entity<CreditDecisionEntity>(entity =>
        {
            entity.ToTable("credit_decisions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Decision).HasMaxLength(20).IsRequired();
            entity.Property(x => x.AiRecommendation).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ModelVersion).HasMaxLength(80).IsRequired();
            entity.Property(x => x.DecidedByReviewer).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Justification).HasMaxLength(2000).IsRequired();
            entity.HasOne(x => x.Proposal)
                .WithMany()
                .HasForeignKey(x => x.ProposalId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.RequestId).IsUnique();
            entity.HasIndex(x => x.DecidedAt);
        });

        modelBuilder.Entity<ApplicantExplanationEntity>(entity =>
        {
            entity.ToTable("applicant_explanations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.MainFactorsJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.RightToContest).HasMaxLength(2000).IsRequired();
            entity.HasOne(x => x.Decision)
                .WithMany()
                .HasForeignKey(x => x.DecisionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(x => x.DecisionId).IsUnique();
        });

        modelBuilder.Entity<ModelScoreObservationEntity>(entity =>
        {
            entity.ToTable("model_score_observations");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Segment).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => new { x.Segment, x.CreatedAt });
            entity.HasIndex(x => x.RequestId);
        });

        modelBuilder.Entity<ModelDriftBaselineEntity>(entity =>
        {
            entity.ToTable("model_drift_baselines");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Segment).HasMaxLength(20).IsRequired();
            entity.Property(x => x.MetricKey).HasMaxLength(40).IsRequired();
            entity.Property(x => x.ExpectedDistributionJson).HasColumnType("jsonb").IsRequired();
            entity.HasIndex(x => new { x.Segment, x.MetricKey }).IsUnique();
        });

        modelBuilder.Entity<ModelDriftAlertEntity>(entity =>
        {
            entity.ToTable("model_drift_alerts");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Segment).HasMaxLength(20).IsRequired();
            entity.Property(x => x.AlertLevel).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ModelVersion).HasMaxLength(80).IsRequired();
            entity.Property(x => x.ChallengerVersion).HasMaxLength(80);
            entity.Property(x => x.FeaturePsiJson).HasColumnType("jsonb").IsRequired();
            entity.HasIndex(x => x.CreatedAt);
            entity.HasIndex(x => x.RequestId);
        });

        modelBuilder.Entity<EarlyWarningSignalEntity>(entity =>
        {
            entity.ToTable("early_warning_signals");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SignalType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.Severity).HasMaxLength(10).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500).IsRequired();
            entity.Property(x => x.EvidenceJson).HasColumnType("jsonb").IsRequired();
            entity.HasIndex(x => x.RequestId);
            entity.HasIndex(x => x.CreatedAt);
            entity.HasIndex(x => new { x.RequestId, x.SignalType });
        });

        modelBuilder.Entity<WatchlistEntryEntity>(entity =>
        {
            entity.ToTable("watchlist_entries");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => x.RequestId);
            entity.HasIndex(x => new { x.Status, x.CreatedAt });
        });

        modelBuilder.Entity<ProviderIntegrationOutcomeEntity>(entity =>
        {
            entity.ToTable("provider_integration_outcomes");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceKey).HasMaxLength(40).IsRequired();
            entity.Property(x => x.OutcomeReason).HasMaxLength(20);
            entity.Property(x => x.FailureReason).HasMaxLength(500);
            entity.Property(x => x.MetricsJson).HasColumnType("jsonb").IsRequired();
            entity.HasIndex(x => new { x.RequestId, x.SourceKey }).IsUnique();
        });

        modelBuilder.Entity<ManualProviderDataEntity>(entity =>
        {
            entity.ToTable("manual_provider_data");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceKey).HasMaxLength(40).IsRequired();
            entity.Property(x => x.ValuesJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.EnteredBy).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Justification).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.RequestId, x.SourceKey }).IsUnique();
        });

        modelBuilder.Entity<DocumentExtractionEntity>(entity =>
        {
            entity.ToTable("document_extractions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.SourceKey).HasMaxLength(40).IsRequired();
            entity.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ExtractedText).HasColumnType("text").IsRequired();
            entity.Property(x => x.ExtractedFieldsJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.PayloadJson).HasColumnType("jsonb").IsRequired();
            entity.Property(x => x.ParsingError).HasMaxLength(500);
            entity.Property(x => x.Justification).HasMaxLength(500);
            entity.Property(x => x.EnteredBy).HasMaxLength(120);
            entity.HasIndex(x => x.RequestId);
            entity.HasIndex(x => new { x.RequestId, x.SourceKey, x.CreatedAt });
        });
    }
}

public sealed class HumanReviewCaseEntity
{
    public Guid RequestId { get; set; }
    public int ScorePoints { get; set; }
    public string RiskClass { get; set; } = string.Empty;
    public string Recommendation { get; set; } = string.Empty;
    public string Reviewer { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public long ConcurrencyVersion { get; set; }
}

public sealed class HumanReviewDecisionEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RequestId { get; set; }
    public string Reviewer { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string Justification { get; set; } = string.Empty;
    public int ReviewDurationMs { get; set; }
    public bool OverrideFlag { get; set; }
    public Guid? BatchId { get; set; }
    public DateTimeOffset DecidedAt { get; set; }
}

public sealed class HumanReviewBatchOperationEntity
{
    public Guid BatchId { get; set; }
    public string Decision { get; set; } = string.Empty;
    public string Justification { get; set; } = string.Empty;
    public int ReviewDurationMs { get; set; }
    public bool OverrideFlag { get; set; }
    public string RequestIdsJson { get; set; } = "[]";
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class AuditLogEntity
{
    public long Id { get; set; }
    public DateTimeOffset EventAt { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string PayloadJson { get; set; } = "{}";
    public string? PrevHash { get; set; }
    public string RowHash { get; set; } = string.Empty;
}

public sealed class CreditRequestEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string ApplicantType { get; set; } = string.Empty;
    public string Segment { get; set; } = string.Empty;
    public decimal AmountRequested { get; set; }
    public int TermMonths { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ApplicantMarket { get; set; } = "PT";
    public string? SubjectTaxId { get; set; }
    public string ConsentsJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; }
    public long ConcurrencyVersion { get; set; }
}

public sealed class ModelRegistryEntryEntity
{
    public Guid Id { get; set; }
    public string Segment { get; set; } = string.Empty;
    public string ModelVersion { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ValidationSummary { get; set; } = string.Empty;
    public string? ApprovalNotes { get; set; }
    public string ModelCardUri { get; set; } = string.Empty;
    public string MetricsJson { get; set; } = "{}";
    public bool FairnessPassed { get; set; }
    public string IndependentValidatedBy { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
}

public sealed class ModelBacktestReportEntity
{
    public Guid Id { get; set; }
    public Guid ModelRegistryId { get; set; }
    public string Segment { get; set; } = string.Empty;
    public string ModelVersion { get; set; } = string.Empty;
    public double Auc { get; set; }
    public double Gini { get; set; }
    public double Brier { get; set; }
    public decimal ObservedDefaultRate { get; set; }
    public decimal PredictedDefaultRate { get; set; }
    public bool Pass { get; set; }
    public string RunBy { get; set; } = string.Empty;
    public DateTimeOffset RunAt { get; set; }
}

public sealed class AmlCaseEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public string RiskRating { get; set; } = string.Empty;
    public bool SanctionsHit { get; set; }
    public bool PepFlag { get; set; }
    public string ScreeningRefsJson { get; set; } = "{}";
    public bool UifReported { get; set; }
    public string? UifReportRef { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class SolvencyAssessmentEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public decimal IncomeVerified { get; set; }
    public decimal TotalCharges { get; set; }
    public decimal Dsti { get; set; }
    public decimal Lti { get; set; }
    public int StressRateBps { get; set; }
    public bool StressPass { get; set; }
    public string MethodNotes { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class CreditScoreEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public int ScorePoints { get; set; }
    public decimal Pd12m { get; set; }
    public string RiskClass { get; set; } = string.Empty;
    public string ReasonCodesJson { get; set; } = "[]";
    public string ShapValuesJson { get; set; } = "{}";
    public string ModelVersion { get; set; } = string.Empty;
    public string FeatureSnapshotHash { get; set; } = string.Empty;
    public string? ChallengerVersion { get; set; }
    public decimal? ChallengerPd12m { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class CreditProposalEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid ScoreId { get; set; }
    public CreditScoreEntity? Score { get; set; }
    public decimal LimitSuggested { get; set; }
    public int TermMonths { get; set; }
    public int RateSpreadBps { get; set; }
    public string GuaranteesJson { get; set; } = "[]";
    public string CovenantsJson { get; set; } = "[]";
    public string NarrativeDossier { get; set; } = string.Empty;
    public bool NarrativeGrounded { get; set; }
    public string? LlmModelVersion { get; set; }
    public string AiRecommendation { get; set; } = string.Empty;
    public DateTimeOffset GeneratedAt { get; set; }
}

public sealed class CreditDecisionEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public Guid ProposalId { get; set; }
    public CreditProposalEntity? Proposal { get; set; }
    public Guid DecidedBy { get; set; }
    public string DecidedByReviewer { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string Justification { get; set; } = string.Empty;
    public string AiRecommendation { get; set; } = string.Empty;
    public bool OverrideFlag { get; set; }
    public int ReviewDurationMs { get; set; }
    public string ModelVersion { get; set; } = string.Empty;
    public DateTimeOffset DecidedAt { get; set; }
}

public sealed class ApplicantExplanationEntity
{
    public Guid Id { get; set; }
    public Guid DecisionId { get; set; }
    public CreditDecisionEntity? Decision { get; set; }
    public string MainFactorsJson { get; set; } = "[]";
    public string RightToContest { get; set; } = string.Empty;
    public DateTimeOffset? DeliveredAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ModelScoreObservationEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public string Segment { get; set; } = string.Empty;
    public double DebtRatio { get; set; }
    public double IncomeStability { get; set; }
    public double ExternalIncidents { get; set; }
    public int ScorePoints { get; set; }
    public decimal Pd12m { get; set; }
    public decimal ChallengerPd12m { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ModelDriftBaselineEntity
{
    public Guid Id { get; set; }
    public string Segment { get; set; } = string.Empty;
    public string MetricKey { get; set; } = string.Empty;
    public string ExpectedDistributionJson { get; set; } = "[]";
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ModelDriftAlertEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public string Segment { get; set; } = string.Empty;
    public double PsiScore { get; set; }
    public double PdDivergence { get; set; }
    public string FeaturePsiJson { get; set; } = "{}";
    public string AlertLevel { get; set; } = string.Empty;
    public string ModelVersion { get; set; } = string.Empty;
    public string? ChallengerVersion { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class EarlyWarningSignalEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public string SignalType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string EvidenceJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class WatchlistEntryEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public string Reason { get; set; } = string.Empty;
    public bool EscalatedToHumanReview { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class ProviderIntegrationOutcomeEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public string SourceKey { get; set; } = string.Empty;
    public bool ApiSuccess { get; set; }
    public string? OutcomeReason { get; set; }
    public string? FailureReason { get; set; }
    public string MetricsJson { get; set; } = "{}";
    public DateTimeOffset RecordedAt { get; set; }
}

public sealed class ManualProviderDataEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public string SourceKey { get; set; } = string.Empty;
    public string ValuesJson { get; set; } = "{}";
    public string EnteredBy { get; set; } = string.Empty;
    public string Justification { get; set; } = string.Empty;
    public DateTimeOffset EnteredAt { get; set; }
}

public sealed class DocumentExtractionEntity
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public string SourceKey { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public string ExtractedText { get; set; } = string.Empty;
    public string ExtractedFieldsJson { get; set; } = "{}";
    public string PayloadJson { get; set; } = "{}";
    public double OcrConfidence { get; set; }
    public double ParsingConfidence { get; set; }
    public string? ParsingError { get; set; }
    public string? Justification { get; set; }
    public string? EnteredBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
}
