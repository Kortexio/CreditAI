using CreditAI.Application.Abstractions;
using CreditAI.Domain.Entities;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CreditAI.Infrastructure.Intake;

public sealed class CreditRequestIntakeService : ICreditRequestIntakeService
{
    private readonly CreditAiDbContext _dbContext;

    public CreditRequestIntakeService(CreditAiDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CreditRequestDto> CreateAsync(CreateCreditRequestCommand command, CancellationToken ct)
    {
        var request = new CreditRequestEntity
        {
            Id = Guid.NewGuid(),
            TenantId = command.TenantId,
            ApplicantType = command.ApplicantType.ToString().ToUpperInvariant(),
            Segment = command.Segment.ToString().ToUpperInvariant(),
            AmountRequested = command.AmountRequested,
            TermMonths = command.TermMonths,
            Purpose = command.Purpose.Trim(),
            Status = CreditRequestStatus.Intake.ToString().ToUpperInvariant(),
            CreatedAt = DateTimeOffset.UtcNow,
            ConcurrencyVersion = 0
        };

        _dbContext.CreditRequests.Add(request);
        await AppendAuditLogAsync(request, ct);
        await _dbContext.SaveChangesAsync(ct);

        return ToDto(request);
    }

    public async Task<CreditRequestDto?> GetByIdAsync(Guid requestId, CancellationToken ct)
    {
        var entity = await _dbContext.CreditRequests
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == requestId, ct);

        return entity is null ? null : ToDto(entity);
    }

    public async Task<IReadOnlyList<CreditRequestDto>> GetLatestAsync(int take, CancellationToken ct)
    {
        var limit = Math.Clamp(take, 1, 100);
        var entities = await _dbContext.CreditRequests
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .ToListAsync(ct);

        return entities.Select(ToDto).ToList();
    }

    private async Task AppendAuditLogAsync(CreditRequestEntity request, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            request.Id,
            request.TenantId,
            request.ApplicantType,
            request.Segment,
            request.AmountRequested,
            request.TermMonths,
            request.Purpose,
            request.Status,
            request.CreatedAt
        });

        var prevHash = await _dbContext.AuditLogs
            .OrderByDescending(x => x.Id)
            .Select(x => x.RowHash)
            .FirstOrDefaultAsync(ct);

        var rowHash = ComputeHash($"{prevHash}|{payload}|{request.Id}|{request.CreatedAt:O}");
        _dbContext.AuditLogs.Add(new AuditLogEntity
        {
            EventAt = DateTimeOffset.UtcNow,
            EventType = "CREDIT_REQUEST_INTAKE_CREATED",
            EntityType = "CreditRequest",
            EntityId = request.Id,
            PayloadJson = payload,
            PrevHash = prevHash,
            RowHash = rowHash
        });
    }

    private static string ComputeHash(string content)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static CreditRequestDto ToDto(CreditRequestEntity entity)
    {
        var applicantType = Enum.Parse<ApplicantType>(entity.ApplicantType, true);
        var segment = Enum.Parse<ApplicantSegment>(entity.Segment, true);
        var status = Enum.Parse<CreditRequestStatus>(entity.Status, true);
        return new CreditRequestDto(
            entity.Id,
            entity.TenantId,
            applicantType,
            segment,
            entity.AmountRequested,
            entity.TermMonths,
            entity.Purpose,
            status,
            entity.CreatedAt);
    }
}
