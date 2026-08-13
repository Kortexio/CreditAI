using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Narrative;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

public sealed class NarrativeGroundingTests
{
    [Fact]
    public void GroundingChecker_ShouldRejectNarrativeWithUnknownNumbers()
    {
        var checker = new NumericNarrativeGroundingChecker();
        var score = BuildScore();
        var proposal = BuildProposal();

        var grounded = checker.IsGrounded(
            "O score é 700 e o limite sugerido é 999999 EUR.",
            score,
            proposal);

        Assert.False(grounded);
    }

    [Fact]
    public void GroundingChecker_ShouldAcceptNarrativeWithOnlyKnownNumbers()
    {
        var checker = new NumericNarrativeGroundingChecker();
        var score = BuildScore();
        var proposal = BuildProposal();

        var grounded = checker.IsGrounded(
            $"Score {score.ScorePoints}, PD {score.Pd12m:0.00}, limite {proposal.SuggestedLimit:0}, prazo {proposal.TermMonths} meses.",
            score,
            proposal);

        Assert.True(grounded);
    }

    [Fact]
    public async Task GuardedWriter_WhenLlmDisabled_ShouldReturnGroundedDeterministicNarrative()
    {
        var writer = new GuardedNarrativeWriter(
            new StubLlmClient(),
            new NumericNarrativeGroundingChecker(),
            Options.Create(new LlmOptions { Enabled = false }),
            Options.Create(new ContextMemoryOptions()));

        var result = await writer.WriteDossierAsync(BuildScore(), BuildProposal(), CancellationToken.None);

        Assert.True(result.IsGrounded);
        Assert.False(string.IsNullOrWhiteSpace(result.Narrative));
        Assert.Equal("deterministic-v1", result.LlmModelVersion);
    }

    [Fact]
    public async Task GuardedWriter_WhenLlmReturnsUngroundedText_ShouldReturnEmptyNarrative()
    {
        var writer = new GuardedNarrativeWriter(
            new StubLlmClient("O cliente tem score 700 e limite 999999 EUR."),
            new NumericNarrativeGroundingChecker(),
            Options.Create(new LlmOptions
            {
                Enabled = true,
                MaxGroundingRetries = 0
            }),
            Options.Create(new ContextMemoryOptions()));

        var result = await writer.WriteDossierAsync(BuildScore(), BuildProposal(), CancellationToken.None);

        Assert.False(result.IsGrounded);
        Assert.Equal(string.Empty, result.Narrative);
    }

    private static ScoreResult BuildScore() =>
        new(
            700,
            0.12,
            RiskClass.Medium,
            [new ReasonCode("RC-01", "Impacto relevante em debt ratio", -35.5)],
            new Dictionary<string, double> { ["debt_ratio"] = -35.5 },
            "consumer-v1.0.0",
            "hash");

    private static CreditProposal BuildProposal() =>
        new(20000, 48, 320, "APPROVED");

    private sealed class StubLlmClient : INarrativeLlmClient
    {
        private readonly string? _content;

        public StubLlmClient(string? content = null) => _content = content;

        public Task<NarrativeLlmResponse?> GenerateAsync(string systemPrompt, string userPrompt, CancellationToken ct, LlmRequestOptions? options = null)
        {
            if (_content is null)
                return Task.FromResult<NarrativeLlmResponse?>(null);

            return Task.FromResult<NarrativeLlmResponse?>(
                new NarrativeLlmResponse(_content, "stub-model"));
        }
    }
}
