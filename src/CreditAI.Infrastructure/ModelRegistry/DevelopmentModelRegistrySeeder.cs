using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CreditAI.Infrastructure.ModelRegistry;

/// <summary>
/// Em desenvolvimento, garante um modelo aprovado por segmento (Consumer, SME, Corporate).
/// </summary>
public sealed class DevelopmentModelRegistrySeeder : IHostedService
{
    private readonly IServiceProvider _services;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<DevelopmentModelRegistrySeeder> _logger;

    public DevelopmentModelRegistrySeeder(
        IServiceProvider services,
        IHostEnvironment environment,
        ILogger<DevelopmentModelRegistrySeeder> logger)
    {
        _services = services;
        _environment = environment;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
            return;

        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CreditAiDbContext>();
        var registry = scope.ServiceProvider.GetRequiredService<IModelRegistryService>();
        var backtesting = scope.ServiceProvider.GetRequiredService<IModelBacktestingService>();

        var targets = new (ApplicantSegment Segment, string Version)[]
        {
            (ApplicantSegment.Consumer, SegmentModelVersions.ConsumerProduction),
            (ApplicantSegment.Sme, SegmentModelVersions.SmeProduction),
            (ApplicantSegment.Corporate, SegmentModelVersions.CorporateProduction)
        };

        foreach (var (segment, version) in targets)
        {
            var hasApproved = await db.ModelRegistryEntries.AsNoTracking()
                .AnyAsync(
                    x => x.Segment == segment.ToString().ToUpperInvariant()
                         && x.ModelVersion == version
                         && x.Status == "APPROVED",
                    cancellationToken);

            if (hasApproved)
                continue;

            try
            {
                var draft = await registry.RegisterDraftAsync(
                    new RegisterModelDraftCommand(
                        segment,
                        version,
                        "Seed desenvolvimento — validacao independente",
                        "seed@creditai.local",
                        $"https://model-cards.creditai.local/{version}",
                        new ModelMetricsDto(0.78, 0.56, 0.32, 0.12, 0.08),
                        true,
                        "validator@creditai.local"),
                    cancellationToken);

                await backtesting.RunBacktestAsync(
                    new RunModelBacktestCommand(draft.Id, "seed@creditai.local"),
                    cancellationToken);

                await registry.ApproveAsync(
                    new ApproveModelCommand(draft.Id, "seed@creditai.local", "Aprovacao automatica dev"),
                    cancellationToken);

                _logger.LogInformation("Modelo {Version} aprovado para segmento {Segment}", version, segment);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Seed de modelo {Version} ignorado (pode ja existir em draft)", version);
            }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
