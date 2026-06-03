using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.ModelRisk;
using CreditAI.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.ModelRegistry;

public sealed class ModelPromotionGate
{
    private readonly ModelPromotionThresholds _thresholds;
    private readonly IModelCardValidator _modelCardValidator;

    public ModelPromotionGate(
        IOptions<ModelPromotionThresholds> thresholds,
        IModelCardValidator modelCardValidator)
    {
        _thresholds = thresholds.Value;
        _modelCardValidator = modelCardValidator;
    }

    public void ValidateForProduction(ModelRegistryEntryEntity entity, ModelBacktestReportEntity? latestBacktest)
    {
        if (string.IsNullOrWhiteSpace(entity.ModelCardUri))
            throw new InvalidOperationException("Gate MRM: model card URI obrigatorio antes de aprovar.");

        _modelCardValidator.EnsureModelCardExists(entity.ModelCardUri);

        if (!entity.FairnessPassed)
            throw new InvalidOperationException("Gate MRM: fairness test deve estar aprovado.");

        if (string.IsNullOrWhiteSpace(entity.IndependentValidatedBy))
            throw new InvalidOperationException("Gate MRM: validacao independente obrigatoria.");

        var metrics = DeserializeMetrics(entity.MetricsJson);
        if (metrics.Auc < _thresholds.MinAuc)
            throw new InvalidOperationException($"Gate MRM: AUC {metrics.Auc:F3} abaixo do minimo {_thresholds.MinAuc:F3}.");

        if (metrics.Gini < _thresholds.MinGini)
            throw new InvalidOperationException($"Gate MRM: Gini {metrics.Gini:F3} abaixo do minimo {_thresholds.MinGini:F3}.");

        if (metrics.Brier > _thresholds.MaxBrier)
            throw new InvalidOperationException($"Gate MRM: Brier {metrics.Brier:F3} acima do maximo {_thresholds.MaxBrier:F3}.");

        if (metrics.Psi > _thresholds.MaxPsi)
            throw new InvalidOperationException($"Gate MRM: PSI {metrics.Psi:F3} acima do maximo {_thresholds.MaxPsi:F3}.");

        if (latestBacktest is null || !latestBacktest.Pass)
            throw new InvalidOperationException("Gate MRM: backtesting com resultado PASS obrigatorio antes de aprovar.");
    }

    public static ModelMetricsDto DeserializeMetrics(string? metricsJson)
    {
        if (string.IsNullOrWhiteSpace(metricsJson))
            throw new InvalidOperationException("Gate MRM: metricas do modelo em falta.");

        var metrics = JsonSerializer.Deserialize<ModelMetricsDto>(metricsJson)
            ?? throw new InvalidOperationException("Gate MRM: metricas JSON invalidas.");

        return metrics;
    }

    public static string SerializeMetrics(ModelMetricsDto metrics) =>
        JsonSerializer.Serialize(metrics);
}
