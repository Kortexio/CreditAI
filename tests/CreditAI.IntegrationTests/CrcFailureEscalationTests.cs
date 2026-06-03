using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class CrcFailureEscalationTests
{
    [Fact]
    public async Task BuildDecisionSnapshot_WhenCrcUnavailable_ShouldRequireManualData_AndAudit()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options);
        var intake = new CreditRequestIntakeService(db);

        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            Guid.NewGuid(),
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            30000,
            36,
            "teste crc falha"), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(db, intake, new FailingCrcGateway());

        var ex = await Assert.ThrowsAsync<ManualDataRequiredException>(() =>
            pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None));

        Assert.Contains(ManualDataSources.Crc, ex.PendingSources);

        var request = await db.CreditRequests.AsNoTracking().SingleAsync(x => x.Id == created.Id);
        Assert.Equal(CreditRequestStatus.AwaitingManualData.ToString().ToUpperInvariant(), request.Status);

        var failureAudit = await db.AuditLogs.AsNoTracking()
            .Where(x => x.EventType == "MANUAL_DATA_REQUIRED" && x.EntityId == created.Id)
            .ToListAsync();

        Assert.Single(failureAudit);
    }

    private sealed class FailingCrcGateway : ICrcGateway
    {
        public Task<CrcConsultationResult> ConsultAsync(Guid requestId, CancellationToken ct) =>
            throw new CrcConsultationUnavailableException(requestId, "CRC indisponivel (simulado).");

        public Task<CrcMonthlyReportResult> SubmitMonthlyReportAsync(CrcMonthlyReportCommand command, CancellationToken ct) =>
            throw new NotImplementedException();

        public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct) =>
            Task.FromResult(new ProviderHealthDto("CRC-FAIL", true, false, null, "indisponivel"));
    }
}
