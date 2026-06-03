using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Pipeline;
using CreditAI.Infrastructure.Scoring;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class CrcGatewayAuditTests
{
    [Fact]
    public async Task BuildDecisionSnapshot_ShouldConsultCrcPerCall_AndAppendAuditEvent()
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
            25000,
            48,
            "teste crc"), CancellationToken.None);

        var crcGateway = new CountingCrcGateway();
        var pipeline = PipelineTestFactory.Create(db, intake, crcGateway);

        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);
        await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        Assert.Equal(2, crcGateway.CallCount);

        var crcAuditEvents = await db.AuditLogs
            .AsNoTracking()
            .Where(x => x.EventType == "CRC_CONSULTED" && x.EntityId == created.Id)
            .ToListAsync();

        Assert.Equal(2, crcAuditEvents.Count);
    }

    private sealed class CountingCrcGateway : ICrcGateway
    {
        public int CallCount { get; private set; }

        public Task<CrcConsultationResult> ConsultAsync(Guid requestId, CancellationToken ct)
        {
            CallCount++;
            return Task.FromResult(new CrcConsultationResult(
                requestId,
                HasActiveIncidents: false,
                ActiveContracts: 1,
                ConsultedAt: DateTimeOffset.UtcNow,
                SourceSystem: "CRC-TEST"));
        }

        public Task<CrcMonthlyReportResult> SubmitMonthlyReportAsync(CrcMonthlyReportCommand command, CancellationToken ct) =>
            Task.FromResult(new CrcMonthlyReportResult("TEST-REF", DateTimeOffset.UtcNow, command.Entries.Count));

        public Task<ProviderHealthDto> CheckHealthAsync(CancellationToken ct) =>
            Task.FromResult(new ProviderHealthDto("CRC-TEST", true, true, 1, null));
    }
}
