namespace CreditAI.Domain.Entities;

public enum ApplicantType
{
    Natural,
    Legal
}

public enum ApplicantSegment
{
    Consumer,
    Sme,
    Corporate
}

public enum CreditRequestStatus
{
    Intake,
    KycInProgress,
    AwaitingManualData,
    Scored,
    HumanReview,
    Decided
}

public sealed class CreditRequest
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public ApplicantType ApplicantType { get; init; }
    public ApplicantSegment Segment { get; init; }
    public decimal AmountRequested { get; init; }
    public int TermMonths { get; init; }
    public string Purpose { get; init; } = string.Empty;
    public CreditRequestStatus Status { get; private set; } = CreditRequestStatus.Intake;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public void MarkAsScored() => Status = CreditRequestStatus.Scored;
    public void MarkAsInHumanReview() => Status = CreditRequestStatus.HumanReview;
}
