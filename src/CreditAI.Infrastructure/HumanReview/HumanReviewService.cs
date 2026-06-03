using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace CreditAI.Infrastructure.HumanReview;

public sealed class HumanReviewService : IHumanReviewService
{
    private readonly CreditAiDbContext _dbContext;
    private readonly ICreditDecisionPipeline _decisionPipeline;
    private readonly ICreditRequestIntakeService _intakeService;
    private readonly ICreditDecisionPackageService _packageService;

    public HumanReviewService(
        CreditAiDbContext dbContext,
        ICreditDecisionPipeline decisionPipeline,
        ICreditRequestIntakeService intakeService,
        ICreditDecisionPackageService packageService)
    {
        _dbContext = dbContext;
        _decisionPipeline = decisionPipeline;
        _intakeService = intakeService;
        _packageService = packageService;
    }

    public async Task<HumanReviewQueueItemDto> EnqueueRequestAsync(EnqueueHumanReviewRequestCommand command, CancellationToken ct)
    {
        var request = await _intakeService.GetByIdAsync(command.RequestId, ct);
        if (request is null)
            throw new InvalidOperationException("RequestId não encontrado.");

        var snapshot = await _decisionPipeline.BuildDecisionSnapshotAsync(command.RequestId, ct);

        var existing = await _dbContext.HumanReviewCases
            .FirstOrDefaultAsync(x => x.RequestId == command.RequestId, ct);

        HumanReviewCaseEntity reviewCase;
        if (existing is not null)
        {
            reviewCase = existing;
            reviewCase.Reviewer = command.Reviewer;
            if (reviewCase.ScorePoints <= 0)
                reviewCase.ScorePoints = snapshot.ScorePoints;
            reviewCase.RiskClass = snapshot.RiskClass;
            reviewCase.Recommendation = $"IA: {snapshot.AiRecommendation} — revisão humana obrigatória";
            reviewCase.ConcurrencyVersion++;
        }
        else
        {
            reviewCase = new HumanReviewCaseEntity
            {
                RequestId = command.RequestId,
                ScorePoints = snapshot.ScorePoints,
                RiskClass = snapshot.RiskClass,
                Recommendation = $"IA: {snapshot.AiRecommendation} — revisão humana obrigatória",
                Reviewer = command.Reviewer,
                CreatedAt = DateTimeOffset.UtcNow,
                ConcurrencyVersion = 0
            };
            _dbContext.HumanReviewCases.Add(reviewCase);
        }

        var requestEntity = await _dbContext.CreditRequests.FirstOrDefaultAsync(x => x.Id == command.RequestId, ct);
        if (requestEntity is not null)
        {
            requestEntity.Status = CreditRequestStatus.HumanReview.ToString().ToUpperInvariant();
            requestEntity.ConcurrencyVersion++;
        }

        await AppendReadAuditLogAsync(
            eventType: "HUMAN_REVIEW_CASE_ENQUEUED",
            entityType: "HumanReviewQueue",
            entityId: command.RequestId,
            payload: JsonSerializer.Serialize(new
            {
                command.RequestId,
                command.Reviewer,
                snapshot.ScorePoints,
                snapshot.RiskClass
            }),
            ct);
        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException("Conflito concorrente ao enfileirar o pedido para revisão humana.", ex);
        }

        return new HumanReviewQueueItemDto(
            reviewCase.RequestId,
            reviewCase.ScorePoints,
            reviewCase.RiskClass,
            reviewCase.Recommendation,
            reviewCase.Reviewer,
            reviewCase.CreatedAt);
    }

    public async Task<IReadOnlyList<HumanReviewQueueItemDto>> GetQueueAsync(CancellationToken ct)
    {

        var queue = await _dbContext.HumanReviewCases
            .AsNoTracking()
            .OrderBy(x => x.CreatedAt)
            .Select(x => new HumanReviewQueueItemDto(
                x.RequestId,
                x.ScorePoints,
                x.RiskClass,
                x.Recommendation,
                x.Reviewer,
                x.CreatedAt))
            .ToListAsync(ct);

        await AppendReadAuditLogAsync(
            eventType: "HUMAN_REVIEW_QUEUE_READ",
            entityType: "HumanReviewQueue",
            entityId: Guid.Empty,
            payload: JsonSerializer.Serialize(new { count = queue.Count }),
            ct);
        await _dbContext.SaveChangesAsync(ct);

        return queue;
    }

    public async Task<HumanReviewDecisionDto> RegisterDecisionAsync(RegisterHumanReviewDecisionCommand command, CancellationToken ct)
    {
        var reviewCase = await _dbContext.HumanReviewCases.FirstOrDefaultAsync(x => x.RequestId == command.RequestId, ct);
        if (reviewCase is null)
            throw new InvalidOperationException("RequestId não encontrado na fila de revisão.");

        var decision = new HumanReviewDecisionEntity
        {
            RequestId = command.RequestId,
            Reviewer = command.Reviewer,
            Decision = command.Decision,
            Justification = command.Justification,
            ReviewDurationMs = command.ReviewDurationMs,
            OverrideFlag = command.OverrideFlag,
            DecidedAt = DateTimeOffset.UtcNow
        };

        await _packageService.FinalizeDecisionAsync(
            new FinalizeCreditDecisionCommand(
                command.RequestId,
                command.Reviewer,
                command.Decision,
                command.Justification,
                command.ReviewDurationMs,
                command.OverrideFlag,
                UseAiRecommendationWhenAligned: false,
                HumanReviewCompleted: true),
            ct);

        _dbContext.HumanReviewDecisions.Add(decision);
        await AppendAuditLogAsync(decision, ct);
        try
        {
            await _dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException("Conflito concorrente ao registar decisão de revisão humana.", ex);
        }

        return new HumanReviewDecisionDto(
            decision.RequestId,
            decision.Reviewer,
            decision.Decision,
            decision.DecidedAt);
    }

    public async Task<IReadOnlyList<HumanReviewDecisionDto>> RegisterBatchDecisionsAsync(RegisterBatchHumanReviewDecisionCommand command, CancellationToken ct)
    {
        if (command.RequestIds.Count == 0)
            return [];

        var existingBatch = await _dbContext.HumanReviewBatchOperations
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.BatchId == command.BatchId, ct);
        if (existingBatch is not null)
        {
            var existingDecisions = await _dbContext.HumanReviewDecisions
                .AsNoTracking()
                .Where(x => x.BatchId == command.BatchId)
                .Select(x => new HumanReviewDecisionDto(
                    x.RequestId,
                    x.Reviewer,
                    x.Decision,
                    x.DecidedAt))
                .ToListAsync(ct);

            if (existingDecisions.Count > 0)
                return existingDecisions;

            throw new InvalidOperationException("BatchId já processado sem decisões recuperáveis.");
        }

        var requestIds = command.RequestIds.Distinct().ToList();
        var cases = await _dbContext.HumanReviewCases
            .Where(x => requestIds.Contains(x.RequestId))
            .ToListAsync(ct);

        if (cases.Count != requestIds.Count)
            throw new InvalidOperationException("Um ou mais RequestIds não existem na fila de revisão.");

        var decisions = new List<HumanReviewDecisionDto>(cases.Count);
        foreach (var reviewCase in cases)
        {
            var decision = new HumanReviewDecisionEntity
            {
                RequestId = reviewCase.RequestId,
                Reviewer = reviewCase.Reviewer,
                Decision = command.Decision,
                Justification = command.Justification,
                ReviewDurationMs = command.ReviewDurationMs,
                OverrideFlag = command.OverrideFlag,
                BatchId = command.BatchId,
                DecidedAt = DateTimeOffset.UtcNow
            };

            _dbContext.HumanReviewDecisions.Add(decision);
            await AppendAuditLogAsync(decision, ct);

            await _packageService.FinalizeDecisionAsync(
                new FinalizeCreditDecisionCommand(
                    reviewCase.RequestId,
                    reviewCase.Reviewer,
                    command.Decision,
                    command.Justification,
                    command.ReviewDurationMs,
                    command.OverrideFlag,
                    UseAiRecommendationWhenAligned: false,
                    HumanReviewCompleted: true),
                ct);

            decisions.Add(new HumanReviewDecisionDto(
                decision.RequestId,
                decision.Reviewer,
                decision.Decision,
                decision.DecidedAt));
        }

        _dbContext.HumanReviewBatchOperations.Add(new HumanReviewBatchOperationEntity
        {
            BatchId = command.BatchId,
            Decision = command.Decision,
            Justification = command.Justification,
            ReviewDurationMs = command.ReviewDurationMs,
            OverrideFlag = command.OverrideFlag,
            RequestIdsJson = JsonSerializer.Serialize(requestIds),
            CreatedAt = DateTimeOffset.UtcNow
        });

        try
        {
            await _dbContext.SaveChangesAsync(ct);
            return decisions;
        }
        catch (DbUpdateException)
        {
            // Conflito concorrente: outro processo pode ter fechado o mesmo BatchId.
            var existingBatchOp = await _dbContext.HumanReviewBatchOperations
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.BatchId == command.BatchId, ct);
            if (existingBatchOp is null)
                throw;

            var existingDecisions = await _dbContext.HumanReviewDecisions
                .AsNoTracking()
                .Where(x => x.BatchId == command.BatchId)
                .Select(x => new HumanReviewDecisionDto(
                    x.RequestId,
                    x.Reviewer,
                    x.Decision,
                    x.DecidedAt))
                .ToListAsync(ct);

            if (existingDecisions.Count == 0)
                throw;

            return existingDecisions;
        }
    }

    public async Task<IReadOnlyList<HumanReviewDecisionHistoryDto>> GetDecisionHistoryAsync(int take, CancellationToken ct)
    {
        var limit = Math.Clamp(take, 1, 200);
        var history = await _dbContext.HumanReviewDecisions
            .AsNoTracking()
            .OrderByDescending(x => x.DecidedAt)
            .Take(limit)
            .Select(x => new HumanReviewDecisionHistoryDto(
                x.RequestId,
                x.Reviewer,
                x.Decision,
                x.Justification,
                x.ReviewDurationMs,
                x.OverrideFlag,
                x.DecidedAt))
            .ToListAsync(ct);

        await AppendReadAuditLogAsync(
            eventType: "HUMAN_REVIEW_HISTORY_READ",
            entityType: "HumanReviewDecision",
            entityId: Guid.Empty,
            payload: JsonSerializer.Serialize(new { take = limit, count = history.Count }),
            ct);
        await _dbContext.SaveChangesAsync(ct);

        return history;
    }

    private Task AppendAuditLogAsync(HumanReviewDecisionEntity decision, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            decision.RequestId,
            decision.Reviewer,
            decision.Decision,
            decision.Justification,
            decision.ReviewDurationMs,
            decision.OverrideFlag,
            decision.DecidedAt
        });

        return AuditLogChainHelper.AppendAsync(
            _dbContext,
            "HUMAN_REVIEW_DECISION_REGISTERED",
            "HumanReviewDecision",
            decision.RequestId,
            payload,
            ct);
    }

    private Task AppendReadAuditLogAsync(string eventType, string entityType, Guid entityId, string payload, CancellationToken ct) =>
        AuditLogChainHelper.AppendAsync(_dbContext, eventType, entityType, entityId, payload, ct);
}
