using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.ModelRisk;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.ModelRegistry;

public sealed class ModelRegistryService : IModelRegistryService
{
    private readonly CreditAiDbContext _dbContext;
    private readonly ModelPromotionGate _promotionGate;

    public ModelRegistryService(CreditAiDbContext dbContext, IOptions<ModelPromotionThresholds> thresholds)
    {
        _dbContext = dbContext;
        _promotionGate = new ModelPromotionGate(thresholds);
    }

    public async Task<IReadOnlyList<ModelRegistryEntryDto>> GetEntriesAsync(ApplicantSegment? segment, CancellationToken ct)
    {
        var query = _dbContext.ModelRegistryEntries.AsNoTracking().AsQueryable();
        if (segment.HasValue)
        {
            var segmentText = segment.Value.ToString().ToUpperInvariant();
            query = query.Where(x => x.Segment == segmentText);
        }

        var entities = await query
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);

        return entities.Select(ToDto).ToList();
    }

    public async Task<ModelRegistryEntryDto> RegisterDraftAsync(RegisterModelDraftCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.ModelVersion))
            throw new InvalidOperationException("ModelVersion e obrigatorio.");

        var exists = await _dbContext.ModelRegistryEntries
            .AnyAsync(x => x.Segment == command.Segment.ToString().ToUpperInvariant() && x.ModelVersion == command.ModelVersion, ct);
        if (exists)
            throw new InvalidOperationException("Ja existe uma entrada para este segmento e versao de modelo.");

        var entity = new ModelRegistryEntryEntity
        {
            Id = Guid.NewGuid(),
            Segment = command.Segment.ToString().ToUpperInvariant(),
            ModelVersion = command.ModelVersion.Trim(),
            Status = "DRAFT",
            ValidationSummary = command.ValidationSummary.Trim(),
            ModelCardUri = command.ModelCardUri.Trim(),
            MetricsJson = ModelPromotionGate.SerializeMetrics(command.Metrics),
            FairnessPassed = command.FairnessPassed,
            IndependentValidatedBy = command.IndependentValidatedBy.Trim(),
            CreatedBy = command.CreatedBy.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.ModelRegistryEntries.Add(entity);
        await _dbContext.SaveChangesAsync(ct);

        return ToDto(entity);
    }

    public async Task<ModelRegistryEntryDto> ApproveAsync(ApproveModelCommand command, CancellationToken ct)
    {
        var entity = await _dbContext.ModelRegistryEntries.FirstOrDefaultAsync(x => x.Id == command.ModelId, ct);
        if (entity is null)
            throw new InvalidOperationException("Modelo nao encontrado no registry.");

        if (!string.Equals(entity.Status, "DRAFT", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(entity.Status, "VALIDATED", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Apenas modelos DRAFT/VALIDATED podem ser aprovados.");
        }

        var backtestReports = await _dbContext.ModelBacktestReports
            .Where(x => x.ModelRegistryId == entity.Id)
            .ToListAsync(ct);
        var latestBacktest = backtestReports.OrderByDescending(x => x.RunAt).FirstOrDefault();

        _promotionGate.ValidateForProduction(entity, latestBacktest);

        var segment = entity.Segment;
        var activeForSegment = await _dbContext.ModelRegistryEntries
            .Where(x => x.Segment == segment && x.Id != entity.Id && x.Status == "APPROVED")
            .ToListAsync(ct);

        foreach (var previous in activeForSegment)
            previous.Status = "RETIRED";

        entity.Status = "APPROVED";
        entity.ApprovedBy = command.ApprovedBy.Trim();
        entity.ApprovalNotes = command.ApprovalNotes.Trim();
        entity.ApprovedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<ModelRegistryEntryDto?> GetCurrentApprovedAsync(ApplicantSegment segment, CancellationToken ct)
    {
        var segmentText = segment.ToString().ToUpperInvariant();
        var entity = await _dbContext.ModelRegistryEntries
            .AsNoTracking()
            .Where(x => x.Segment == segmentText && x.Status == "APPROVED")
            .OrderByDescending(x => x.ApprovedAt)
            .FirstOrDefaultAsync(ct);

        return entity is null ? null : ToDto(entity);
    }

    private static ModelRegistryEntryDto ToDto(ModelRegistryEntryEntity x)
    {
        ModelMetricsDto? metrics = null;
        if (!string.IsNullOrWhiteSpace(x.MetricsJson))
        {
            try
            {
                metrics = ModelPromotionGate.DeserializeMetrics(x.MetricsJson);
            }
            catch
            {
                metrics = null;
            }
        }

        return new ModelRegistryEntryDto(
            x.Id,
            Enum.Parse<ApplicantSegment>(x.Segment, true),
            x.ModelVersion,
            x.Status,
            x.ValidationSummary,
            x.ApprovalNotes,
            x.CreatedBy,
            x.CreatedAt,
            x.ApprovedBy,
            x.ApprovedAt,
            x.ModelCardUri,
            metrics,
            x.FairnessPassed,
            x.IndependentValidatedBy);
    }
}
