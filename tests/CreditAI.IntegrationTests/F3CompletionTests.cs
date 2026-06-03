using System.Text;
using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Aml;
using CreditAI.Infrastructure.DecisionPackage;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.ManualData;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Providers;
using CreditAI.Infrastructure.Regulatory;
using CreditAI.Infrastructure.Solvency;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class F3CompletionTests
{
    [Fact]
    public void AmlSolvencyCompliancePolicy_ShouldDocumentConsumerSolvencyRequirement()
    {
        Assert.True(AmlSolvencyCompliancePolicy.ConsumerRequiresSolvencyAssessment("Natural", "Consumer"));
        Assert.False(AmlSolvencyCompliancePolicy.ConsumerRequiresSolvencyAssessment("Legal", "Sme"));
    }

    [Fact]
    public async Task ScreenAsync_ShouldPersistRiskFactorsInScreeningRefs()
    {
        await using var db = CreateDb();
        var service = new AmlScreeningService(db, new StubWorldCheckScreeningClient(), new ManualDataEntryService(db));
        var requestId = Guid.NewGuid();

        await service.ScreenAsync(
            new AmlScreeningCommand(requestId, "Natural", "Consumer", 60_000, AmlScreeningMarkers.PepTest),
            CancellationToken.None);

        var entity = await db.AmlCases.AsNoTracking().SingleAsync(x => x.RequestId == requestId);
        Assert.Contains("riskFactors", entity.ScreeningRefsJson, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("HIGH", entity.RiskRating);
    }

    [Fact]
    public async Task ExportGoAml_AfterUifReport_ShouldReturnValidXmlAndAudit()
    {
        await using var db = CreateDb();
        var aml = new AmlScreeningService(db, new StubWorldCheckScreeningClient(), new ManualDataEntryService(db));
        var export = new UifGoAmlExportService(db);
        var requestId = Guid.NewGuid();

        var screened = await aml.ScreenAsync(
            new AmlScreeningCommand(requestId, "Natural", "Consumer", 5000, AmlScreeningMarkers.PepTest),
            CancellationToken.None);
        var reported = await aml.ReportToUifAsync(
            new ReportAmlToUifCommand(screened.CaseId, "aml@creditai.local"),
            CancellationToken.None);

        var result = await export.ExportCaseAsync(screened.CaseId, CancellationToken.None);

        var xml = Encoding.UTF8.GetString(result.Content);
        Assert.Contains("<goAML>", xml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(requestId.ToString(), xml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(reported.UifReportRef!, xml, StringComparison.OrdinalIgnoreCase);

        var audit = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.EventType == "GOAML_EXPORTED" && x.EntityId == requestId);
        Assert.NotNull(audit);
    }

    [Fact]
    public async Task Pipeline_WhenPepFlag_ShouldEscalateEnhancedDueDiligence()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            15000,
            36,
            AmlScreeningMarkers.PepTest), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);
        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        var request = await db.CreditRequests.AsNoTracking().SingleAsync(x => x.Id == created.Id);
        Assert.Equal(CreditRequestStatus.HumanReview.ToString().ToUpperInvariant(), request.Status);

        var eddAudit = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.EventType == "AML_PEP_ENHANCED_DUE_DILIGENCE" && x.EntityId == created.Id);
        Assert.NotNull(eddAudit);
    }

    [Fact]
    public async Task Dossier_ShouldIncludeAmlAndSolvencyAfterPipeline()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(db, intake, modelRegistry: registry);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            14000,
            36,
            "f3 dossier"), CancellationToken.None);

        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        var dossier = await new CreditDossierService(
            db,
            intake,
            new CreditDecisionPackageService(db),
            new DeterministicSolvencyAssessor(db),
            new AmlScreeningService(db, new StubWorldCheckScreeningClient(), new ManualDataEntryService(db)),
            new ApplicantExplanationService(db)).GetDossierAsync(created.Id, CancellationToken.None);

        Assert.NotNull(dossier);
        Assert.NotNull(dossier!.Solvency);
        Assert.NotNull(dossier.AmlCase);
        Assert.Contains("DL 133/2009", dossier.Solvency!.MethodNotes, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CrcMonthlyReport_ShouldAppendAuditViaChainHelper()
    {
        await using var db = CreateDb();
        var service = new CrcMonthlyReportService(new StubCrcGateway(db), db);
        var requestId = Guid.NewGuid();

        await service.SubmitAsync(
            new CrcMonthlyReportCommand(2026, 6, [new CrcMonthlyReportEntry(requestId, 12_000)]),
            CancellationToken.None);

        var audit = await db.AuditLogs.AsNoTracking()
            .SingleAsync(x => x.EventType == "CRC_MONTHLY_REPORT_SUBMITTED");
        Assert.False(string.IsNullOrWhiteSpace(audit.RowHash));
    }

    private static CreditAiDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        return new CreditAiDbContext(options);
    }
}
