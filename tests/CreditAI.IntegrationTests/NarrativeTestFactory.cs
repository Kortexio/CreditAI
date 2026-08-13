using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Narrative;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

internal static class NarrativeTestFactory
{
    public static INarrativeWriter CreateWriter() =>
        new GuardedNarrativeWriter(
            new NoOpLlmClient(),
            new NumericNarrativeGroundingChecker(),
            Options.Create(new LlmOptions { Enabled = false }),
            Options.Create(new ContextMemoryOptions()));

    private sealed class NoOpLlmClient : INarrativeLlmClient
    {
        public Task<NarrativeLlmResponse?> GenerateAsync(string systemPrompt, string userPrompt, CancellationToken ct, LlmRequestOptions? options = null) =>
            Task.FromResult<NarrativeLlmResponse?>(null);
    }
}
