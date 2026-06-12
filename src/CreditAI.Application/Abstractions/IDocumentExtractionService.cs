namespace CreditAI.Application.Abstractions;

public interface IDocumentExtractionService
{
    Task<DocumentExtractionDto> SaveProcessingResultAsync(SaveDocumentExtractionCommand command, CancellationToken ct);
    Task<DocumentExtractionDto?> GetAsync(Guid extractionId, CancellationToken ct);
    Task<IReadOnlyList<DocumentExtractionDto>> ListByRequestAsync(Guid requestId, CancellationToken ct);
    Task<DocumentExtractionDto> UpdateFieldsAsync(UpdateDocumentExtractionCommand command, CancellationToken ct);
    Task<DocumentExtractionDto> SubmitAsync(SubmitDocumentExtractionCommand command, CancellationToken ct);
}

public sealed record SaveDocumentExtractionCommand(
    Guid RequestId,
    string SourceKey,
    string FileName,
    string ExtractedText,
    IReadOnlyDictionary<string, string> ExtractedFields,
    double OcrConfidence,
    double ParsingConfidence,
    string? ParsingError);

public sealed record UpdateDocumentExtractionCommand(
    Guid ExtractionId,
    string ExtractedText,
    IReadOnlyDictionary<string, string> ExtractedFields);

public sealed record SubmitDocumentExtractionCommand(
    Guid ExtractionId,
    string EnteredBy,
    string Justification,
    IReadOnlyDictionary<string, string> ExtractedFields);

public sealed record DocumentExtractionDto(
    Guid Id,
    Guid RequestId,
    string SourceKey,
    string FileName,
    string Status,
    string ExtractedText,
    IReadOnlyDictionary<string, string> ExtractedFields,
    string PayloadJson,
    double OcrConfidence,
    double ParsingConfidence,
    string? ParsingError,
    string? Justification,
    string? EnteredBy,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SubmittedAt);
