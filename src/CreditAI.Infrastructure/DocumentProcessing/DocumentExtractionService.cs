using System.Text.Json;
using CreditAI.Application.Abstractions;
using CreditAI.Application.Compliance;
using CreditAI.Infrastructure.Audit;
using CreditAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Infrastructure.DocumentProcessing;

public sealed class DocumentExtractionService : IDocumentExtractionService
{
    private readonly CreditAiDbContext _db;
    private readonly IManualDataEntryService _manualData;

    public DocumentExtractionService(CreditAiDbContext db, IManualDataEntryService manualData)
    {
        _db = db;
        _manualData = manualData;
    }

    public async Task<DocumentExtractionDto> SaveProcessingResultAsync(
        SaveDocumentExtractionCommand command,
        CancellationToken ct)
    {
        var sourceKey = ManualDataEntryPolicy.NormalizeSourceKey(command.SourceKey);
        var fields = MergeWithFieldDefinitions(sourceKey, command.ExtractedFields);
        var payloadJson = BuildPayloadJson(command.ExtractedText, fields, command);

        var entity = new DocumentExtractionEntity
        {
            Id = Guid.NewGuid(),
            RequestId = command.RequestId,
            SourceKey = sourceKey,
            FileName = command.FileName,
            Status = DocumentExtractionStatuses.Draft,
            ExtractedText = command.ExtractedText,
            ExtractedFieldsJson = JsonSerializer.Serialize(fields),
            PayloadJson = payloadJson,
            OcrConfidence = command.OcrConfidence,
            ParsingConfidence = command.ParsingConfidence,
            ParsingError = command.ParsingError,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _db.DocumentExtractions.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<DocumentExtractionDto?> GetAsync(Guid extractionId, CancellationToken ct)
    {
        var entity = await _db.DocumentExtractions.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == extractionId, ct);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<IReadOnlyList<DocumentExtractionDto>> ListByRequestAsync(Guid requestId, CancellationToken ct)
    {
        var items = await _db.DocumentExtractions.AsNoTracking()
            .Where(x => x.RequestId == requestId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<DocumentExtractionDto> UpdateFieldsAsync(
        UpdateDocumentExtractionCommand command,
        CancellationToken ct)
    {
        var entity = await _db.DocumentExtractions
            .FirstOrDefaultAsync(x => x.Id == command.ExtractionId, ct)
            ?? throw new InvalidOperationException("Extração de documento não encontrada.");

        if (entity.Status == DocumentExtractionStatuses.Submitted)
            throw new InvalidOperationException("Extração já submetida e não pode ser alterada.");

        entity.ExtractedText = command.ExtractedText;
        entity.ExtractedFieldsJson = JsonSerializer.Serialize(command.ExtractedFields);
        entity.PayloadJson = BuildPayloadJson(command.ExtractedText, command.ExtractedFields, entity);
        entity.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<DocumentExtractionDto> SubmitAsync(
        SubmitDocumentExtractionCommand command,
        CancellationToken ct)
    {
        var entity = await _db.DocumentExtractions
            .FirstOrDefaultAsync(x => x.Id == command.ExtractionId, ct)
            ?? throw new InvalidOperationException("Extração de documento não encontrada.");

        entity.ExtractedFieldsJson = JsonSerializer.Serialize(command.ExtractedFields);
        entity.PayloadJson = BuildPayloadJson(entity.ExtractedText, command.ExtractedFields, entity);
        entity.Status = DocumentExtractionStatuses.Submitted;
        entity.Justification = command.Justification.Trim();
        entity.EnteredBy = command.EnteredBy.Trim();
        entity.SubmittedAt = DateTimeOffset.UtcNow;
        entity.UpdatedAt = entity.SubmittedAt;

        await _manualData.SubmitAsync(new SubmitManualDataCommand(
            entity.RequestId,
            entity.SourceKey,
            command.EnteredBy,
            command.Justification,
            command.ExtractedFields), ct);

        await AuditLogChainHelper.AppendAsync(
            _db,
            "DOCUMENT_EXTRACTION_SUBMITTED",
            "DocumentExtraction",
            entity.Id,
            entity.PayloadJson,
            ct);

        await _db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    private static Dictionary<string, string> MergeWithFieldDefinitions(
        string sourceKey,
        IReadOnlyDictionary<string, string> extractedFields)
    {
        var result = new Dictionary<string, string>();
        foreach (var field in ManualDataEntryPolicy.FieldDefinitions(sourceKey))
        {
            result[field.Key] = extractedFields.TryGetValue(field.Key, out var value) ? value : string.Empty;
        }

        foreach (var kv in extractedFields)
        {
            result[kv.Key] = kv.Value;
        }

        return result;
    }

    private static readonly JsonSerializerOptions PrettyJson = new() { WriteIndented = true };

    private static string BuildPayloadJson(
        string extractedText,
        IReadOnlyDictionary<string, string> fields,
        SaveDocumentExtractionCommand command) =>
        JsonSerializer.Serialize(new
        {
            source = command.SourceKey,
            fileName = command.FileName,
            extractedFields = fields,
            ocrConfidence = Math.Round(command.OcrConfidence, 4),
            parsingConfidence = Math.Round(command.ParsingConfidence, 4),
            parsingError = command.ParsingError,
            savedAt = DateTimeOffset.UtcNow
        }, PrettyJson);

    private static string BuildPayloadJson(
        string extractedText,
        IReadOnlyDictionary<string, string> fields,
        DocumentExtractionEntity entity) =>
        JsonSerializer.Serialize(new
        {
            source = entity.SourceKey,
            fileName = entity.FileName,
            extractedFields = fields,
            ocrConfidence = Math.Round(entity.OcrConfidence, 4),
            parsingConfidence = Math.Round(entity.ParsingConfidence, 4),
            parsingError = entity.ParsingError,
            status = entity.Status,
            savedAt = DateTimeOffset.UtcNow
        }, PrettyJson);

    private static DocumentExtractionDto ToDto(DocumentExtractionEntity entity)
    {
        var fields = JsonSerializer.Deserialize<Dictionary<string, string>>(entity.ExtractedFieldsJson)
            ?? new Dictionary<string, string>();

        return new DocumentExtractionDto(
            entity.Id,
            entity.RequestId,
            entity.SourceKey,
            entity.FileName,
            entity.Status,
            entity.ExtractedText,
            fields,
            entity.PayloadJson,
            entity.OcrConfidence,
            entity.ParsingConfidence,
            entity.ParsingError,
            entity.Justification,
            entity.EnteredBy,
            entity.CreatedAt,
            entity.SubmittedAt);
    }
}

internal static class DocumentExtractionStatuses
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
}
