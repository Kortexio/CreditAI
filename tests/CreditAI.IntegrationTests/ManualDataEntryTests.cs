using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.ManualData;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Pipeline;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class ManualDataEntryTests
{
    [Fact]
    public async Task Pipeline_WhenCrcUnavailable_ShouldRequireManualData()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var pipeline = PipelineTestFactory.Create(
            db,
            intake,
            crcGateway: new CreditAI.Infrastructure.Providers.StubCrcGateway(db),
            modelRegistry: registry);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            15_000,
            36,
            "teste CRC-UNAVAILABLE consumo"), CancellationToken.None);

        var ex = await Assert.ThrowsAsync<ManualDataRequiredException>(
            () => pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None));

        Assert.Contains(ManualDataSources.Crc, ex.PendingSources);

        var request = await db.CreditRequests.AsNoTracking().SingleAsync(x => x.Id == created.Id);
        Assert.Equal(CreditRequestStatus.AwaitingManualData.ToString().ToUpperInvariant(), request.Status);

        var form = await new ManualDataEntryService(db).GetFormAsync(created.Id, CancellationToken.None);
        Assert.True(form.FormEnabled);
        Assert.True(form.Sources.Single(x => x.SourceKey == ManualDataSources.Crc).FormEnabled);
    }

    [Fact]
    public async Task SubmitManualCrc_ShouldAllowPipelineToContinue()
    {
        await using var db = CreateDb();
        await ModelRegistryTestHelper.RegisterAllSegmentsApprovedAsync(db, CancellationToken.None);
        var intake = new CreditRequestIntakeService(db);
        var (registry, _) = ModelRegistryTestHelper.CreateServices(db);
        var manualData = new ManualDataEntryService(db);
        var pipeline = PipelineTestFactory.Create(
            db,
            intake,
            crcGateway: new CreditAI.Infrastructure.Providers.StubCrcGateway(db),
            modelRegistry: registry);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            15_000,
            36,
            "CRC-UNAVAILABLE PROVIDER-FAIL-Yapily"), CancellationToken.None);

        await Assert.ThrowsAsync<ManualDataRequiredException>(
            () => pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None));

        await manualData.SubmitAsync(new SubmitManualDataCommand(
            created.Id,
            ManualDataSources.Crc,
            "analyst@creditai.local",
            "CRC validado manualmente em registo interno.",
            new Dictionary<string, string>
            {
                ["has_active_incidents"] = "false",
                ["active_contracts"] = "1"
            }), CancellationToken.None);

        await Assert.ThrowsAsync<ManualDataRequiredException>(
            () => pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None));

        await manualData.SubmitAsync(new SubmitManualDataCommand(
            created.Id,
            ManualDataSources.Yapily,
            "analyst@creditai.local",
            "Rendimento confirmado por extratos em papel.",
            new Dictionary<string, string>
            {
                ["monthly_net_income"] = "2800",
                ["income_stability_index"] = "0.72"
            }), CancellationToken.None);

        var snapshot = await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);
        Assert.True(snapshot.ScorePoints > 0);
        Assert.False(string.IsNullOrWhiteSpace(snapshot.RiskClass));

        var audit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EventType == "MANUAL_PROVIDER_DATA_SUBMITTED")
            .ToListAsync();
        Assert.True(audit.Count >= 2);
    }

    [Fact]
    public void ManualDataEntryPolicy_EmptyMetrics_ShouldRequireManualEntry()
    {
        var reason = ManualDataEntryPolicy.ClassifyProviderFetch(
            true,
            new Dictionary<string, double>(),
            ManualDataSources.Yapily);
        Assert.Equal("Empty", reason);
    }

    private static CreditAiDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        return new CreditAiDbContext(options);
    }
}
