using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Domain.Entities;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Narrative;

public sealed class GuardedNarrativeWriter : INarrativeWriter
{
    private const string SystemPrompt = """
        És um assistente de crédito num banco supervisionado.
        Escreve apenas em português (PT-PT).
        Usa exclusivamente os números fornecidos no JSON de entrada.
        Não inventes valores, percentagens, limites, prazos ou decisões novas.
        Não calcules score, PD, limite, taxa ou recomendação.
        """;

    private readonly INarrativeLlmClient _llmClient;
    private readonly INarrativeGroundingChecker _groundingChecker;
    private readonly LlmOptions _options;
    private readonly ContextMemoryOptions _cmOptions;

    public GuardedNarrativeWriter(
        INarrativeLlmClient llmClient,
        INarrativeGroundingChecker groundingChecker,
        IOptions<LlmOptions> options,
        IOptions<ContextMemoryOptions> cmOptions)
    {
        _llmClient = llmClient;
        _groundingChecker = groundingChecker;
        _options = options.Value;
        _cmOptions = cmOptions.Value;
    }

    public async Task<NarrativeWriteResult> WriteDossierAsync(
        ScoreResult score,
        CreditProposal proposal,
        CancellationToken ct)
    {
        if (!_options.Enabled && !_cmOptions.IsConfigured)
            return BuildDeterministicResult(score, proposal);

        var factsJson = NarrativeFactsSerializer.ToJson(score, proposal);
        var userPrompt = $"""
            Com base apenas nestes factos já calculados, redige um dossier técnico breve para analista:
            {factsJson}
            """;

        var attempts = Math.Max(1, _options.MaxGroundingRetries + 1);
        string? modelVersion = null;

        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var llmResponse = await _llmClient.GenerateAsync(SystemPrompt, userPrompt, ct);
            if (llmResponse is null)
                break;

            modelVersion = llmResponse.ModelVersion;
            if (_groundingChecker.IsGrounded(llmResponse.Content, score, proposal))
            {
                return new NarrativeWriteResult(
                    llmResponse.Content,
                    IsGrounded: true,
                    modelVersion);
            }

            userPrompt = $"""
                A resposta anterior incluiu números não suportados pelos factos.
                Reescreve usando apenas estes factos, sem introduzir novos números:
                {factsJson}
                """;
        }

        return new NarrativeWriteResult(string.Empty, IsGrounded: false, modelVersion);
    }

    private NarrativeWriteResult BuildDeterministicResult(ScoreResult score, CreditProposal proposal)
    {
        var segmentLabel = NarrativeCompliancePolicy.DescribeSegmentFromModelVersion(score.ModelVersion);
        var reasonText = string.Join("; ", score.ReasonCodes.Select(x => x.Description));
        var dossier = $"""
            Dossier tecnico de credito (deterministico) — segmento {segmentLabel}
            - Score: {score.ScorePoints}
            - Probabilidade de incumprimento: {score.Pd12m:0.00}
            - Classe de risco: {score.RiskClass}
            - Limite sugerido: {proposal.SuggestedLimit:0} EUR
            - Prazo sugerido: {proposal.TermMonths} meses
            - Spread (pontos base): {proposal.RateSpreadBps}
            - Recomendacao: {proposal.DecisionRecommendation}
            - Principais fatores: {reasonText}
            """;

        var isGrounded = _groundingChecker.IsGrounded(dossier, score, proposal);
        return new NarrativeWriteResult(
            isGrounded ? dossier : string.Empty,
            isGrounded,
            LlmModelVersion: "deterministic-v1");
    }
}
