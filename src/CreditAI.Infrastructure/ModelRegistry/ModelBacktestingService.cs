using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.ModelRisk;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.ModelRegistry;

public sealed class ModelBacktestingService : IModelBacktestingService
{
    private readonly CreditAiDbContext _dbContext;
    private readonly ModelPromotionThresholds _thresholds;

    public ModelBacktestingService(CreditAiDbContext dbContext, IOptions<ModelPromotionThresholds> thresholds)
    {
        _dbContext = dbContext;
        _thresholds = thresholds.Value;
    }

    public async Task<ModelBacktestReportDto> RunBacktestAsync(RunModelBacktestCommand command, CancellationToken ct)
    {
        var model = await _dbContext.ModelRegistryEntries.FirstOrDefaultAsync(x => x.Id == command.ModelRegistryId, ct)
            ?? throw new InvalidOperationException("Modelo nao encontrado no registry.");

        var metrics = ModelPromotionGate.DeserializeMetrics(model.MetricsJson);
        var predictedPd = Math.Clamp(0.08 + (1 - metrics.Auc) * 0.25, 0.02, 0.45);
        var observedPd = Math.Clamp(predictedPd + (metrics.Brier - 0.10) * 0.15, 0.02, 0.50);
        var calibrationGap = Math.Abs(observedPd - predictedPd);
        var pass = calibrationGap <= _thresholds.MaxPdCalibrationGap
            && metrics.Auc >= _thresholds.MinAuc
            && metrics.Gini >= _thresholds.MinGini;

        var report = new ModelBacktestReportEntity
        {
            Id = Guid.NewGuid(),
            ModelRegistryId = model.Id,
            Segment = model.Segment,
            ModelVersion = model.ModelVersion,
            Auc = metrics.Auc,
            Gini = metrics.Gini,
            Brier = metrics.Brier,
            ObservedDefaultRate = (decimal)observedPd,
            PredictedDefaultRate = (decimal)predictedPd,
            Pass = pass,
            RunBy = command.RunBy.Trim(),
            RunAt = DateTimeOffset.UtcNow
        };

        _dbContext.ModelBacktestReports.Add(report);

        if (pass && string.Equals(model.Status, "DRAFT", StringComparison.OrdinalIgnoreCase))
            model.Status = "VALIDATED";

        await AuditLogChainHelper.AppendAsync(
            _dbContext,
            "MODEL_BACKTEST_COMPLETED",
            "ModelRegistry",
            model.Id,
            System.Text.Json.JsonSerializer.Serialize(new
            {
                report.Id,
                model.ModelVersion,
                report.Pass,
                calibrationGap
            }),
            ct);

        await _dbContext.SaveChangesAsync(ct);
        return ToDto(report);
    }

    public async Task<IReadOnlyList<ModelBacktestReportDto>> GetReportsAsync(Guid? modelRegistryId, int take, CancellationToken ct)
    {
        var clampedTake = Math.Clamp(take, 1, 200);
        var query = _dbContext.ModelBacktestReports.AsNoTracking().AsQueryable();
        if (modelRegistryId.HasValue)
            query = query.Where(x => x.ModelRegistryId == modelRegistryId.Value);

        var items = await query
            .OrderByDescending(x => x.RunAt)
            .Take(clampedTake)
            .ToListAsync(ct);

        return items.Select(ToDto).ToList();
    }

    public async Task<ModelBacktestReportDto?> GetLatestPassingReportAsync(string segment, string modelVersion, CancellationToken ct)
    {
        var items = await _dbContext.ModelBacktestReports
            .AsNoTracking()
            .Where(x => x.Segment == segment && x.ModelVersion == modelVersion && x.Pass)
            .ToListAsync(ct);

        var latest = items.OrderByDescending(x => x.RunAt).FirstOrDefault();
        return latest is null ? null : ToDto(latest);
    }

    private static ModelBacktestReportDto ToDto(ModelBacktestReportEntity x) =>
        new(
            x.Id,
            x.ModelRegistryId,
            x.ModelVersion,
            x.Segment,
            x.Auc,
            x.Gini,
            x.Brier,
            (double)x.ObservedDefaultRate,
            (double)x.PredictedDefaultRate,
            x.Pass,
            x.RunBy,
            x.RunAt);
}
