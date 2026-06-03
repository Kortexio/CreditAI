using CreditAI.Application.Abstractions;

namespace CreditAI.Web.Services;

public sealed record BuildCreditDecisionResult(CreditDecisionSnapshot? Snapshot, bool ManualDataRequired);

public sealed record ResumePipelineResult(CreditDecisionSnapshot? Snapshot, bool ManualDataStillRequired);
