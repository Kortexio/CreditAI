namespace CreditAI.Application.Abstractions;

public interface ISolvencyAssessor
{
    Task<SolvencyAssessmentResult> AssessAsync(SolvencyAssessmentCommand command, CancellationToken ct);

    Task<SolvencyAssessmentDto?> GetByRequestIdAsync(Guid requestId, CancellationToken ct);
}

public static class SolvencyAssessmentMarkers
{
    public const string StressFailTest = "SOLVENCY-STRESS-FAIL";
}

public sealed record SolvencyAssessmentCommand(
    Guid RequestId,
    string ApplicantType,
    string Segment,
    decimal AmountRequested,
    int TermMonths,
    string Purpose,
    int ActiveCrcContracts,
    bool CrcHasIncidents,
    decimal? OpenBankingMonthlyIncome = null,
    bool OpenBankingUsed = false
);

public sealed record SolvencyAssessmentResult(
    Guid AssessmentId,
    Guid RequestId,
    decimal IncomeVerified,
    decimal TotalCharges,
    decimal Dsti,
    decimal Lti,
    int StressRateBps,
    bool StressPass,
    string MethodNotes,
    bool RequiresHumanReview
);

public sealed record SolvencyAssessmentDto(
    Guid Id,
    Guid RequestId,
    decimal IncomeVerified,
    decimal TotalCharges,
    decimal Dsti,
    decimal Lti,
    int StressRateBps,
    bool StressPass,
    string MethodNotes,
    DateTimeOffset CreatedAt
);
