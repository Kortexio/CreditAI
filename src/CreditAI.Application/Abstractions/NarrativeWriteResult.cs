namespace CreditAI.Application.Abstractions;

public sealed record NarrativeWriteResult(
    string Narrative,
    bool IsGrounded,
    string? LlmModelVersion
);
