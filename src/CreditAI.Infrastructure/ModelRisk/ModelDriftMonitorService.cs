using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.ModelRisk;

public sealed class ModelDriftMonitorService : IModelDriftMonitor
{
    private const int BucketCount = 5;

    private readonly CreditAiDbContext _dbContext;
    private readonly ModelRiskOptions _options;

    public ModelDriftMonitorService(CreditAiDbContext dbContext, IOptions<ModelRiskOptions> options)
    {
        _dbContext = dbContext;
        _options = options.Value;
    }

    public async Task<ModelDriftEvaluationResult> RecordAndEvaluateAsync(
        ModelDriftEvaluationCommand command,
        CancellationToken ct)
    {
        var segment = command.Segment.ToString().ToUpperInvariant();
        var debtRatio = command.Features.Values.TryGetValue("debt_ratio", out var d) ? d : 0.45;
        var incomeStability = command.Features.Values.TryGetValue("income_stability", out var s) ? s : 0.7;
        var externalIncidents = command.Features.Values.TryGetValue("external_incidents_12m", out var i) ? i : 0;

        _dbContext.ModelScoreObservations.Add(new ModelScoreObservationEntity
        {
            Id = Guid.NewGuid(),
            RequestId = command.RequestId,
            Segment = segment,
            DebtRatio = debtRatio,
            IncomeStability = incomeStability,
            ExternalIncidents = externalIncidents,
            ScorePoints = command.PrimaryScore.ScorePoints,
            Pd12m = (decimal)command.PrimaryScore.Pd12m,
            ChallengerPd12m = (decimal)command.ChallengerScore.Pd12m,
            CreatedAt = DateTimeOffset.UtcNow
        });

        await EnsureBaselinesAsync(segment, ct);

        var pdDivergence = Math.Round(
            Math.Abs(command.PrimaryScore.Pd12m - command.ChallengerScore.Pd12m),
            4);

        var pdDivergenceAlert = pdDivergence >= _options.PdDivergenceThreshold;

        var recent = await _dbContext.ModelScoreObservations
            .AsNoTracking()
            .Where(x => x.Segment == segment)
            .ToListAsync(ct);

        var window = recent
            .OrderByDescending(x => x.CreatedAt)
            .Take(_options.RollingWindowSize)
            .ToList();

        var featurePsi = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var psiValues = new List<double>();

        if (window.Count >= _options.MinObservationsForPsi)
        {
            foreach (var metric in new[] { "debt_ratio", "income_stability", "external_incidents_12m", "score_points" })
            {
                var baseline = await _dbContext.ModelDriftBaselines
                    .AsNoTracking()
                    .FirstAsync(x => x.Segment == segment && x.MetricKey == metric, ct);

                var expected = JsonSerializer.Deserialize<double[]>(baseline.ExpectedDistributionJson)
                    ?? UniformDistribution();

                var actualCounts = metric switch
                {
                    "debt_ratio" => Bucketize(window.Select(x => x.DebtRatio)),
                    "income_stability" => Bucketize(window.Select(x => x.IncomeStability)),
                    "external_incidents_12m" => Bucketize(window.Select(x => x.ExternalIncidents / 3.0)),
                    _ => ScoreBucketize(window.Select(x => x.ScorePoints))
                };

                var actual = PopulationStabilityCalculator.ToPercentages(actualCounts);
                var psi = PopulationStabilityCalculator.CalculatePsi(expected.ToList(), actual);
                featurePsi[metric] = psi;
                psiValues.Add(psi);
            }
        }

        var psiScore = psiValues.Count == 0 ? 0 : Math.Round(psiValues.Average(), 4);
        var psiAlert = psiScore >= _options.PsiAlertThreshold;
        var requiresHumanReview = psiAlert || pdDivergenceAlert;

        if (requiresHumanReview)
        {
            var alertLevel = psiAlert && pdDivergenceAlert ? "HIGH" : "MEDIUM";
            _dbContext.ModelDriftAlerts.Add(new ModelDriftAlertEntity
            {
                Id = Guid.NewGuid(),
                RequestId = command.RequestId,
                Segment = segment,
                PsiScore = psiScore,
                PdDivergence = pdDivergence,
                FeaturePsiJson = JsonSerializer.Serialize(featurePsi),
                AlertLevel = alertLevel,
                ModelVersion = command.PrimaryScore.ModelVersion,
                ChallengerVersion = command.ChallengerScore.ModelVersion,
                CreatedAt = DateTimeOffset.UtcNow
            });

            await AuditLogChainHelper.AppendAsync(
                _dbContext,
                "MODEL_DRIFT_ALERT",
                "CreditRequest",
                command.RequestId,
                JsonSerializer.Serialize(new
                {
                    command.RequestId,
                    psiScore,
                    pdDivergence,
                    alertLevel,
                    featurePsi
                }),
                ct);
        }

        await _dbContext.SaveChangesAsync(ct);

        return new ModelDriftEvaluationResult(
            psiScore,
            pdDivergence,
            psiAlert,
            pdDivergenceAlert,
            requiresHumanReview,
            featurePsi);
    }

    public async Task<IReadOnlyList<ModelDriftAlertDto>> GetAlertsAsync(ApplicantSegment? segment, int take, CancellationToken ct)
    {
        var clampedTake = Math.Clamp(take, 1, 200);
        var query = _dbContext.ModelDriftAlerts.AsNoTracking().AsQueryable();

        if (segment.HasValue)
        {
            var segmentText = segment.Value.ToString().ToUpperInvariant();
            query = query.Where(x => x.Segment == segmentText);
        }

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Take(clampedTake)
            .ToListAsync(ct);

        return items.Select(x => new ModelDriftAlertDto(
            x.Id,
            x.RequestId,
            Enum.Parse<ApplicantSegment>(x.Segment, true),
            x.PsiScore,
            x.PdDivergence,
            x.AlertLevel,
            x.ModelVersion,
            x.ChallengerVersion,
            x.CreatedAt)).ToList();
    }

    private async Task EnsureBaselinesAsync(string segment, CancellationToken ct)
    {
        var metrics = new[] { "debt_ratio", "income_stability", "external_incidents_12m", "score_points" };
        foreach (var metric in metrics)
        {
            var exists = await _dbContext.ModelDriftBaselines
                .AnyAsync(x => x.Segment == segment && x.MetricKey == metric, ct);

            if (exists)
                continue;

            _dbContext.ModelDriftBaselines.Add(new ModelDriftBaselineEntity
            {
                Id = Guid.NewGuid(),
                Segment = segment,
                MetricKey = metric,
                ExpectedDistributionJson = JsonSerializer.Serialize(UniformDistribution()),
                CreatedAt = DateTimeOffset.UtcNow
            });
        }

        await _dbContext.SaveChangesAsync(ct);
    }

    private static int[] Bucketize(IEnumerable<double> values)
    {
        var counts = new int[BucketCount];
        foreach (var value in values)
        {
            var bucket = PopulationStabilityCalculator.ResolveBucket(value, BucketCount);
            counts[bucket]++;
        }

        return counts;
    }

    private static int[] ScoreBucketize(IEnumerable<int> scorePoints)
    {
        var counts = new int[BucketCount];
        foreach (var score in scorePoints)
        {
            var bucket = PopulationStabilityCalculator.ResolveScoreBucket(score, BucketCount);
            counts[bucket]++;
        }

        return counts;
    }

    private static double[] UniformDistribution() =>
        Enumerable.Repeat(1.0 / BucketCount, BucketCount).ToArray();
}
