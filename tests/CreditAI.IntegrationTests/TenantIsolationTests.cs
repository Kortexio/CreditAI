using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Intake;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.IntegrationTests;

public sealed class TenantIsolationTests
{
    [Fact]
    public async Task Intake_ShouldPersistTenantId()
    {
        var tenantId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        await using var db = new CreditAiDbContext(options, NullTenantContext.Instance);
        var intake = new CreditRequestIntakeService(db);
        var created = await intake.CreateAsync(new CreateCreditRequestCommand(
            tenantId,
            ApplicantType.Natural,
            ApplicantSegment.Consumer,
            5000,
            12,
            "tenant persist"), CancellationToken.None);

        var entity = await db.CreditRequests.AsNoTracking().SingleAsync(x => x.Id == created.Id);
        Assert.Equal(tenantId, entity.TenantId);
    }

    [Fact]
    public void DbContext_WithTenantFilter_ShouldConfigureWithoutError()
    {
        var options = new DbContextOptionsBuilder<CreditAiDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        using var db = new CreditAiDbContext(options, new FixedTenantContext(Guid.NewGuid()));
        Assert.NotNull(db.Model.FindEntityType(typeof(CreditRequestEntity)));
    }

    private sealed class FixedTenantContext : ITenantContext
    {
        public FixedTenantContext(Guid tenantId) => TenantId = tenantId;

        public Guid? TenantId { get; }

        public bool IsFilterEnabled => true;
    }
}
