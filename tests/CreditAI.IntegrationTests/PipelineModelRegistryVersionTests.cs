using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Pipeline;
using CreditAI.Infrastructure.Scoring;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class PipelineModelRegistryVersionTests
{
    [Fact]
    public async Task BuildDecisionSnapshot_ShouldUseApprovedModelVersionFromRegistry()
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
            15000,
            36,
            "model-version-test"), CancellationToken.None);

        var pipeline = PipelineTestFactory.Create(
            db,
            intake,
            modelRegistry: ModelRegistryTestFactory.CreateService("consumer-v2.0.0"));

        var snapshot = await pipeline.BuildDecisionSnapshotAsync(created.Id, CancellationToken.None);

        Assert.Equal("consumer-v2.0.0", snapshot.ModelVersion);
    }

}
