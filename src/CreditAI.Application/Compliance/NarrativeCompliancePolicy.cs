using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;

namespace CreditAI.Application.Compliance;

/// <summary>
/// Regras F4 — multi-segmento, narrativa LLM com grounding obrigatório, open banking.
/// </summary>
public static class NarrativeCompliancePolicy
{
    public static string PersistableNarrativeText(string? narrative, bool isGrounded) =>
        isGrounded && !string.IsNullOrWhiteSpace(narrative) ? narrative : string.Empty;

    public static bool ShouldAuditGroundingFailure(bool isGrounded, bool hasAttemptedLlm) =>
        hasAttemptedLlm && !isGrounded;

    public static string DescribeSegmentFromModelVersion(string modelVersion)
    {
        if (modelVersion.Contains("sme", StringComparison.OrdinalIgnoreCase))
            return "PME";
        if (modelVersion.Contains("corporate", StringComparison.OrdinalIgnoreCase))
            return "Corporate";
        return "Consumo";
    }

    public static bool OpenBankingAppliesToSegment(ApplicantSegment segment) =>
        segment is ApplicantSegment.Consumer or ApplicantSegment.Sme;

    public static string ExpectedProductionModelVersion(ApplicantSegment segment) =>
        SegmentModelVersions.ForSegment(segment);

    public static bool ModelVersionMatchesSegment(string modelVersion, ApplicantSegment segment) =>
        string.Equals(modelVersion, ExpectedProductionModelVersion(segment), StringComparison.OrdinalIgnoreCase)
        || modelVersion.Contains(segment.ToString(), StringComparison.OrdinalIgnoreCase);
}
