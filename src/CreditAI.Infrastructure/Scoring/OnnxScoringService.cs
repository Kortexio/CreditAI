using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace CreditAI.Infrastructure.Scoring;

/// <summary>
/// Inferência ONNX (Azure ML export). Fallback para scorecard determinístico se artefacto ausente.
/// </summary>
public sealed class OnnxScoringService : IDisposable
{
    private readonly OnnxScoringOptions _options;
    private readonly ILogger<OnnxScoringService> _logger;
    private readonly Dictionary<string, InferenceSession> _sessions = new(StringComparer.OrdinalIgnoreCase);

    public OnnxScoringService(IOptions<OnnxScoringOptions> options, ILogger<OnnxScoringService> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public bool TryScoreProduction(ScoringRequest request, out ScoreResult? result)
    {
        result = null;
        if (!_options.Enabled)
            return false;

        var modelVersion = request.ApprovedModelVersion
            ?? SegmentModelVersions.ForSegment(request.Segment);

        if (TryRunOnnx(modelVersion, request, out var onnxPd))
        {
            result = BuildFromPd(request, onnxPd, modelVersion, inferenceSource: "ONNX");
            _logger.LogInformation(
                "Scoring ONNX requestId={Snapshot} model={Model} pd={Pd}",
                request.Features.SnapshotHash,
                modelVersion,
                onnxPd);
            return true;
        }

        if (_options.UseSimulatorWhenArtifactMissing)
        {
            var profile = SegmentScoringProfiles.Score(request, challenger: false);
            var simulatedPd = Math.Clamp(profile.Pd12m * 1.02, 0.01, 0.75);
            result = BuildFromPd(request, simulatedPd, modelVersion, inferenceSource: "ONNX_SIMULATOR");
            _logger.LogInformation(
                "Scoring ONNX simulator model={Model} pd={Pd}",
                modelVersion,
                simulatedPd);
            return true;
        }

        return false;
    }

    private bool TryRunOnnx(string modelVersion, ScoringRequest request, out double pd12m)
    {
        pd12m = 0;
        var path = ResolveArtifactPath(modelVersion);
        if (!File.Exists(path))
            return false;

        try
        {
            var session = GetOrCreateSession(modelVersion, path);
            var vector = BuildFeatureVector(request.Features);
            var inputName = session.InputMetadata.Keys.First();
            var dimensions = session.InputMetadata[inputName].Dimensions;
            var featureCount = dimensions.Length == 2 ? dimensions[1] : vector.Length;
            var tensor = new DenseTensor<float>(new[] { 1, featureCount });
            for (var i = 0; i < featureCount && i < vector.Length; i++)
                tensor[0, i] = vector[i];

            using var outputs = session.Run([NamedOnnxValue.CreateFromTensor(inputName, tensor)]);
            var output = outputs.First();
            pd12m = ExtractPd(output);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha inferencia ONNX para {Model}; fallback determinístico", modelVersion);
            return false;
        }
    }

    private static double ExtractPd(DisposableNamedOnnxValue output)
    {
        if (output.AsTensor<float>() is { } tensor)
            return Math.Clamp(tensor.ToArray().FirstOrDefault(), 0.01, 0.99);

        if (output.AsEnumerable<float>() is { } enumerable)
            return Math.Clamp(enumerable.FirstOrDefault(), 0.01, 0.99);

        return 0.12;
    }

    private float[] BuildFeatureVector(FeatureVector features)
    {
        var values = new float[_options.FeatureOrder.Length];
        for (var i = 0; i < _options.FeatureOrder.Length; i++)
        {
            var key = _options.FeatureOrder[i];
            values[i] = features.Values.TryGetValue(key, out var v) ? (float)v : 0f;
        }

        return values;
    }

    private static ScoreResult BuildFromPd(ScoringRequest request, double pd, string modelVersion, string inferenceSource)
    {
        var points = (int)Math.Round(1000 - (pd * 1000), MidpointRounding.AwayFromZero);
        var risk = pd switch
        {
            <= 0.08 => RiskClass.Low,
            <= 0.18 => RiskClass.Medium,
            <= 0.32 => RiskClass.High,
            _ => RiskClass.VeryHigh
        };

        var shap = request.Features.Values.ToDictionary(
            kvp => kvp.Key,
            kvp => Math.Round(kvp.Value * (kvp.Value > 0 ? 50 : -50), 2));

        var reasons = shap
            .OrderBy(k => k.Value)
            .Take(3)
            .Select((k, idx) => new ReasonCode(
                $"ONNX-{idx + 1:00}",
                $"{inferenceSource}: {k.Key.Replace('_', ' ')}",
                k.Value))
            .ToList();

        return new ScoreResult(
            points,
            pd,
            risk,
            reasons,
            shap,
            modelVersion,
            request.Features.SnapshotHash);
    }

    private string ResolveArtifactPath(string modelVersion) =>
        Path.Combine(_options.ArtifactsDirectory, $"{modelVersion}.onnx");

    private InferenceSession GetOrCreateSession(string modelVersion, string path)
    {
        if (_sessions.TryGetValue(modelVersion, out var existing))
            return existing;

        var session = new InferenceSession(path);
        _sessions[modelVersion] = session;
        return session;
    }

    public void Dispose()
    {
        foreach (var session in _sessions.Values)
            session.Dispose();
        _sessions.Clear();
    }
}
