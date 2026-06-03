using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.Regulatory;

public sealed class ApplicantExplanationService : IApplicantExplanationService
{
    private readonly CreditAiDbContext _dbContext;

    public ApplicantExplanationService(CreditAiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ApplicantExplanationDto?> GetByRequestIdAsync(Guid requestId, CancellationToken ct)
    {
        var decision = await _dbContext.CreditDecisions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.RequestId == requestId, ct);

        if (decision is null)
            return null;

        var explanation = await _dbContext.ApplicantExplanations
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.DecisionId == decision.Id, ct);

        if (explanation is null)
            return null;

        var factors = DeserializeFactors(explanation.MainFactorsJson);

        return new ApplicantExplanationDto(
            explanation.Id,
            requestId,
            decision.Id,
            decision.Decision,
            factors,
            explanation.RightToContest,
            explanation.DeliveredAt);
    }

    private static IReadOnlyList<ExplanationFactorDto> DeserializeFactors(string json)
    {
        try
        {
            var factors = JsonSerializer.Deserialize<List<ExplanationFactorDto>>(json);
            return factors ?? [];
        }
        catch
        {
            return [];
        }
    }
}
