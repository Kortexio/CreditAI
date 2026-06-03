using CreditAI.Domain.Entities;

namespace CreditAI.Application.Abstractions;

public sealed record ScoringRequest(
    FeatureVector Features,
    ApplicantSegment Segment,
    string? ApprovedModelVersion = null);

public static class SegmentModelVersions
{
    public const string ConsumerProduction = "consumer-v1.0.0";
    public const string SmeProduction = "sme-v1.0.0";
    public const string CorporateProduction = "corporate-v1.0.0";
    public const string ConsumerChallenger = "consumer-challenger-v1.0.0";
    public const string SmeChallenger = "sme-challenger-v1.0.0";
    public const string CorporateChallenger = "corporate-challenger-v1.0.0";

    public static string ForSegment(ApplicantSegment segment) =>
        segment switch
        {
            ApplicantSegment.Sme => SmeProduction,
            ApplicantSegment.Corporate => CorporateProduction,
            _ => ConsumerProduction
        };
}
